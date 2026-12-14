using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace StS2UnDoFloor;

/// <summary>
/// Disk copy of the checkpoint list so floors survive quitting the game.
/// Layout: &lt;user data&gt;/mod_configs/StS2-UnDoFloor/profile&lt;N&gt;/&lt;run start time&gt;/act00_row03_col02_Entered.json
/// One folder per run (keyed by the run's StartTime, which never changes within a run) inside the save profile's own
/// folder; when a different run starts recording, only that profile's other run folders are pruned, so each save
/// profile keeps its own run in progress.
/// <para>
/// Versions up to 0.3.x kept the run folders directly under the mod folder, shared by every profile, and starting a
/// run on one profile wiped another profile's run in progress. Such a legacy folder is moved into the current
/// profile's folder the first time its run is opened, and is otherwise deleted only once no profile's current run
/// uses it.
/// </para>
/// </summary>
internal static class CheckpointStore
{
    private static readonly string Root = Path.Combine(OS.GetUserDataDir(), "mod_configs", UnDoFloorMod.Id);

    /// <summary>The game's save profiles are numbered 1 to 3 (SaveManager loops over them the same way).</summary>
    private const int ProfileCount = 3;

    private static readonly AccessTools.FieldRef<SaveManager, ISaveStore> SaveStoreField =
        AccessTools.FieldRefAccess<SaveManager, ISaveStore>("_saveStore");

    private static readonly Regex StartTimePattern = new Regex("\"start_time\"\\s*:\\s*(\\d+)", RegexOptions.CultureInvariant);

    /// <summary>Runs whose legacy folder has already been looked for in this session.</summary>
    private static readonly HashSet<(int Profile, long Run)> MigrationChecked = new HashSet<(int, long)>();

    private static string ProfileRoot(int profileId) => Path.Combine(Root, $"profile{profileId}");

    private static string LegacyRunDir(long runStartTime) => Path.Combine(Root, runStartTime.ToString());

    private static string RunDir(long runStartTime)
    {
        int profileId = SaveManager.Instance.CurrentProfileId;
        string dir = Path.Combine(ProfileRoot(profileId), runStartTime.ToString());
        if (MigrationChecked.Add((profileId, runStartTime)))
        {
            MigrateLegacyRunDir(runStartTime, dir);
        }
        return dir;
    }

    /// <summary>Moves a pre-0.4 shared folder for this run into the current profile's folder.</summary>
    private static void MigrateLegacyRunDir(long runStartTime, string dir)
    {
        string legacy = LegacyRunDir(runStartTime);
        try
        {
            if (!Directory.Exists(legacy) || Directory.Exists(dir))
            {
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(dir)!);
            Directory.Move(legacy, dir);
            Log.Info($"[{UnDoFloorMod.Id}] Moved legacy run checkpoints {legacy} to {dir}.");
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not move legacy run checkpoints {legacy}: {e.Message}");
        }
    }

    public static List<FloorCheckpoint> Load(long runStartTime)
    {
        List<FloorCheckpoint> result = new List<FloorCheckpoint>();
        string dir = RunDir(runStartTime);
        if (!Directory.Exists(dir))
        {
            return result;
        }
        foreach (string file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                result.Add(FloorCheckpoint.FromJson(File.ReadAllText(file)));
            }
            catch (Exception e)
            {
                Log.Warn($"[{UnDoFloorMod.Id}] Skipping unreadable checkpoint file {file}: {e.Message}");
            }
        }
        Log.Info($"[{UnDoFloorMod.Id}] Loaded {result.Count} checkpoints from {dir}.");
        return result;
    }

    public static void Write(FloorCheckpoint checkpoint)
    {
        try
        {
            string dir = RunDir(checkpoint.RunStartTime);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, checkpoint.FileName), checkpoint.Json);
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to write checkpoint {checkpoint}:\n{e}");
        }
    }

    public static void Delete(FloorCheckpoint checkpoint)
    {
        try
        {
            File.Delete(Path.Combine(RunDir(checkpoint.RunStartTime), checkpoint.FileName));
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not delete checkpoint {checkpoint}: {e.Message}");
        }
    }

    /// <summary>
    /// Marker file: the player rewound this run with "count as a loss" ticked, so the run is recorded as a loss when
    /// it ends (see <see cref="RewoundRuns.OnRewound"/>). Not *.json, so <see cref="Load"/> skips it.
    /// </summary>
    private const string CountsAsLossMarkerFile = "counts_as_loss.flag";

    public static bool CountsAsLoss(long runStartTime)
    {
        try
        {
            return File.Exists(Path.Combine(RunDir(runStartTime), CountsAsLossMarkerFile));
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not check the counts-as-loss marker: {e.Message}");
            return false;
        }
    }

    public static void MarkCountsAsLoss(long runStartTime)
    {
        try
        {
            string dir = RunDir(runStartTime);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, CountsAsLossMarkerFile), DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to write the counts-as-loss marker:\n{e}");
        }
    }

    private const string ConsumedBundlesFile = "cloud_bundles_seen.txt";

    /// <summary>True when the run folder has a consumed-bundle list at all (absent before this version first ran on the run).</summary>
    public static bool HasConsumedBundleList(long runStartTime)
    {
        return File.Exists(Path.Combine(RunDir(runStartTime), ConsumedBundlesFile));
    }

    /// <summary>Creates an empty consumed-bundle list if there is none, so the run is known to be tracked from here on.</summary>
    public static void EnsureConsumedBundleList(long runStartTime)
    {
        try
        {
            string dir = RunDir(runStartTime);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, ConsumedBundlesFile);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, "");
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not create the consumed-bundle list: {e.Message}");
        }
    }

    /// <summary>
    /// True when a cloud bundle with this fingerprint has already been merged into, or written from, this run's
    /// checkpoints (see CloudCheckpointSync): such a bundle carries nothing newer than the folder itself. The list is
    /// append-only for the run's lifetime (one 64-char line per upload, pruned with the run) so a bundle can never
    /// come back as "unseen"; when the list cannot be read the bundle is reported consumed, since merging on a guess
    /// could overwrite local checkpoints while skipping only delays a merge. Not a *.json file, so <see cref="Load"/>
    /// never sees it.
    /// </summary>
    public static bool IsBundleConsumed(long runStartTime, string fingerprint)
    {
        try
        {
            string path = Path.Combine(RunDir(runStartTime), ConsumedBundlesFile);
            return File.Exists(path) && Array.IndexOf(File.ReadAllLines(path), fingerprint) >= 0;
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not read the consumed-bundle list; treating the bundle as already merged: {e.Message}");
            return true;
        }
    }

    /// <summary>
    /// Appends a bundle fingerprint to the consumed list. With <paramref name="createDir"/> false, nothing is written
    /// when the run folder is gone (an upload finishing after <see cref="PruneOtherRuns"/> must not resurrect the folder).
    /// </summary>
    public static void MarkBundleConsumed(long runStartTime, string fingerprint, bool createDir)
    {
        try
        {
            string dir = RunDir(runStartTime);
            if (!Directory.Exists(dir))
            {
                if (!createDir)
                {
                    return;
                }
                Directory.CreateDirectory(dir);
            }
            string path = Path.Combine(dir, ConsumedBundlesFile);
            if (File.Exists(path) && Array.IndexOf(File.ReadAllLines(path), fingerprint) >= 0)
            {
                return;
            }
            File.AppendAllText(path, fingerprint + "\n");
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not update the consumed-bundle list: {e.Message}");
        }
    }

    /// <summary>
    /// Removes every run folder of the current profile except the one for <paramref name="keepRunStartTime"/>, plus
    /// any legacy shared folder that no profile's current run uses any more. Other profiles' folders are never touched.
    /// </summary>
    public static void PruneOtherRuns(long keepRunStartTime)
    {
        string keep = RunDir(keepRunStartTime);
        string? profileRoot = Path.GetDirectoryName(keep);
        if (profileRoot != null && Directory.Exists(profileRoot))
        {
            foreach (string dir in Directory.GetDirectories(profileRoot))
            {
                if (!string.Equals(Path.GetFullPath(dir), Path.GetFullPath(keep), StringComparison.OrdinalIgnoreCase))
                {
                    DeleteRunDir(dir);
                }
            }
        }
        PruneLegacyRunDirs(keepRunStartTime);
    }

    /// <summary>
    /// Legacy folders are named by a bare run StartTime directly under the mod folder. One that is the current run of
    /// some profile is kept (it moves into that profile's folder when the run is next played); when a profile's run
    /// save cannot be read, every legacy folder is kept, since deleting on a guess could lose a run's checkpoints.
    /// </summary>
    private static void PruneLegacyRunDirs(long keepRunStartTime)
    {
        if (!Directory.Exists(Root))
        {
            return;
        }
        List<string> legacyDirs = new List<string>();
        foreach (string dir in Directory.GetDirectories(Root))
        {
            if (long.TryParse(Path.GetFileName(dir), out _))
            {
                legacyDirs.Add(dir);
            }
        }
        if (legacyDirs.Count == 0)
        {
            return;
        }
        HashSet<long>? inUse = CurrentRunStartTimesOfAllProfiles();
        if (inUse == null)
        {
            return;
        }
        inUse.Add(keepRunStartTime);
        foreach (string dir in legacyDirs)
        {
            if (!inUse.Contains(long.Parse(Path.GetFileName(dir))))
            {
                DeleteRunDir(dir);
            }
        }
    }

    /// <summary>The StartTime of every profile's singleplayer run in progress, or null when a run save could not be read.</summary>
    private static HashSet<long>? CurrentRunStartTimesOfAllProfiles()
    {
        HashSet<long> result = new HashSet<long>();
        try
        {
            ISaveStore store = SaveStoreField(SaveManager.Instance);
            for (int profileId = 1; profileId <= ProfileCount; profileId++)
            {
                string path = RunSaveManager.GetRunSavePath(profileId, "current_run.save");
                if (!store.FileExists(path))
                {
                    continue;
                }
                Match match = StartTimePattern.Match(store.ReadFile(path) ?? "");
                if (!match.Success)
                {
                    Log.Warn($"[{UnDoFloorMod.Id}] No start_time in {path}; keeping legacy run folders.");
                    return null;
                }
                result.Add(long.Parse(match.Groups[1].Value));
            }
            return result;
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not read the profiles' run saves; keeping legacy run folders: {e.Message}");
            return null;
        }
    }

    private static void DeleteRunDir(string dir)
    {
        try
        {
            Directory.Delete(dir, recursive: true);
            Log.Info($"[{UnDoFloorMod.Id}] Pruned old run checkpoints at {dir}.");
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not prune {dir}: {e.Message}");
        }
    }
}
