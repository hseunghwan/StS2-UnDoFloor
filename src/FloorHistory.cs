using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace StS2UnDoFloor;

/// <summary>
/// Every run save the game has written for the current run, in memory, mirrored to disk by
/// <see cref="CheckpointStore"/> (the source of truth) and, when Steam is up, to Steam Cloud as one bundle by
/// <see cref="CloudCheckpointSync"/>. Nothing is dropped on rewind: an abandoned timeline's checkpoints stay so the
/// player can jump forward into it again; a slot (act, node, kind) is simply overwritten when that node is saved again.
/// The game saves on room entry (RunManager.EnterMapPointInternal) and again when a
/// combat is won or an event finishes (the "pre-finished" save), so those two moments become the Entered / Completed
/// checkpoints of each floor.
/// </summary>
public static class FloorHistory
{
    private static readonly List<FloorCheckpoint> _checkpoints = new List<FloorCheckpoint>();

    private static long? _loadedRunStartTime;

    public static IReadOnlyList<FloorCheckpoint> Checkpoints => _checkpoints;

    public static event Action? Changed;

    /// <summary>
    /// Whether the maps show checkpoints at all (<see cref="ModSettings.ShowCheckpoints"/>). The queries below are what
    /// every map UI reads, so while this is off they report nothing and the maps behave as if the mod held no
    /// checkpoints; recording goes on regardless.
    /// </summary>
    public static bool Shown
    {
        get => ModSettings.ShowCheckpoints;
        set
        {
            if (ModSettings.ShowCheckpoints == value)
            {
                return;
            }
            ModSettings.ShowCheckpoints = value;
            Changed?.Invoke();
        }
    }

    private static IEnumerable<FloorCheckpoint> Visible => Shown ? _checkpoints : Enumerable.Empty<FloorCheckpoint>();

    public static IEnumerable<FloorCheckpoint> ForCoord(int actIndex, MapCoord coord)
    {
        return Visible.Where(c => c.ActIndex == actIndex && c.Coord == coord).OrderBy(c => c.Kind);
    }

    public static bool HasAny(int actIndex, MapCoord coord)
    {
        return Visible.Any(c => c.ActIndex == actIndex && c.Coord == coord);
    }

    /// <summary>Act indexes that have at least one checkpoint, ascending.</summary>
    public static IEnumerable<int> ActsWithCheckpoints()
    {
        return Visible.Select(c => c.ActIndex).Distinct().OrderBy(a => a);
    }

    /// <summary>The most recent checkpoint of an act; its save carries that act's map and full visited-node list.</summary>
    public static FloorCheckpoint? LatestInAct(int actIndex)
    {
        return Visible
            .Where(c => c.ActIndex == actIndex)
            .OrderByDescending(c => c.Coord.row)
            .ThenByDescending(c => c.Kind)
            .FirstOrDefault();
    }

    /// <summary>Makes sure the list reflects the run identified by <paramref name="runStartTime"/>, loading from disk if needed.</summary>
    public static void EnsureLoaded(long runStartTime)
    {
        if (_loadedRunStartTime == runStartTime)
        {
            return;
        }
        if (_loadedRunStartTime != null)
        {
            Log.Info($"[{UnDoFloorMod.Id}] Run changed; dropping {_checkpoints.Count} in-memory checkpoints.");
        }
        _checkpoints.Clear();
        _checkpoints.AddRange(CheckpointStore.Load(runStartTime));
        CheckpointStore.PruneOtherRuns(runStartTime);
        MergeCloudBundle(runStartTime);
        _loadedRunStartTime = runStartTime;
        Changed?.Invoke();
    }

    /// <summary>
    /// Folds the checkpoints the startup cloud sync brought down into the local list. Slots only the cloud has are
    /// added; on a slot both sides have, the cloud copy wins (it is what the other PC saved last). Everything merged
    /// is written to <see cref="CheckpointStore"/> so from here on the run behaves exactly as if it had been played here.
    /// </summary>
    private static void MergeCloudBundle(long runStartTime)
    {
        List<FloorCheckpoint> fromCloud = CloudCheckpointSync.LoadForRun(runStartTime, _checkpoints.Count > 0, out string? fingerprint);
        if (fromCloud.Count == 0 || fingerprint == null)
        {
            return;
        }
        int replaced = 0;
        foreach (FloorCheckpoint checkpoint in fromCloud)
        {
            replaced += _checkpoints.RemoveAll(c => c.SameSlot(checkpoint));
            _checkpoints.Add(checkpoint);
            CheckpointStore.Write(checkpoint);
        }
        CloudCheckpointSync.MarkMerged(runStartTime, fingerprint);
        Log.Info($"[{UnDoFloorMod.Id}] Merged {fromCloud.Count} cloud checkpoints ({replaced} replaced local slots); {_checkpoints.Count} total.");
    }

    /// <summary>
    /// Drops every checkpoint the run reached after <paramref name="target"/>: later acts, later floors of its act,
    /// and the Completed point of its own node when the target is the Entered one. Nodes on the target's floor in
    /// other columns are earlier abandoned branches, not later floors, so they stay.
    /// </summary>
    internal static void DiscardLaterThan(FloorCheckpoint target)
    {
        List<FloorCheckpoint> later = _checkpoints.Where(c => c.IsLaterThan(target)).ToList();
        if (later.Count == 0)
        {
            return;
        }
        foreach (FloorCheckpoint checkpoint in later)
        {
            _checkpoints.Remove(checkpoint);
            CheckpointStore.Delete(checkpoint);
        }
        Log.Info($"[{UnDoFloorMod.Id}] Discarded {later.Count} checkpoints after {target} (total {_checkpoints.Count}).");
        CloudCheckpointSync.ScheduleUpload(target.RunStartTime, _checkpoints);
        Changed?.Invoke();
    }

    internal static void Record(SerializableRun save)
    {
        if (save.VisitedMapCoords.Count == 0)
        {
            // Between acts / before the first node there is nothing on the map to click.
            return;
        }
        EnsureLoaded(save.StartTime);
        FloorCheckpoint checkpoint = FloorCheckpoint.FromSave(save);
        _checkpoints.RemoveAll(c => c.SameSlot(checkpoint));
        _checkpoints.Add(checkpoint);
        CheckpointStore.Write(checkpoint);
        Log.Info($"[{UnDoFloorMod.Id}] Checkpoint recorded: {checkpoint} (total {_checkpoints.Count}).");
        // The whole run goes up every time (one fixed cloud file per profile); a first-time upload after updating the
        // mod carries the checkpoints an older version had already written to disk.
        CloudCheckpointSync.ScheduleUpload(save.StartTime, _checkpoints);
        Changed?.Invoke();
    }

}

/// <summary>
/// Every run save passes through this overload (RunSaveManager.SaveRun(SerializableRun, bool)), including the
/// reload-count resave done when a save is loaded. Multiplayer saves are ignored: this mod is singleplayer only.
/// </summary>
[HarmonyPatch(typeof(RunSaveManager), nameof(RunSaveManager.SaveRun), typeof(SerializableRun), typeof(bool))]
internal static class RunSaveManager_SaveRun_Patch
{
    private static void Prefix(SerializableRun save, bool isMultiplayer)
    {
        if (isMultiplayer)
        {
            return;
        }
        try
        {
            FloorHistory.Record(save);
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to record checkpoint:\n{e}");
        }
    }
}
