using System;
using System.IO;
using System.Text.Json;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace StS2UnDoFloor;

/// <summary>
/// The mod's own preferences, kept in &lt;user data&gt;/mod_configs/StS2-UnDoFloor/settings.json. The file sits beside
/// the per-run folders, which are the only things <see cref="CheckpointStore.PruneOtherRuns"/> deletes, so it outlives
/// every run. An unreadable file means defaults.
/// </summary>
internal static class ModSettings
{
    private static readonly string FilePath = Path.Combine(OS.GetUserDataDir(), "mod_configs", UnDoFloorMod.Id, "settings.json");

    private const string CountRewoundRunsAsLossesKey = "count_rewound_runs_as_losses";

    private const string ShowCheckpointsKey = "show_checkpoints";

    private static (bool CountRewoundRunsAsLosses, bool ShowCheckpoints)? _values;

    private static (bool CountRewoundRunsAsLosses, bool ShowCheckpoints) Values => _values ??= Load();

    /// <summary>
    /// Opt-in default for the rewind dialog's "count as a loss" checkbox: a rewind made with it ticked records that run
    /// as a loss even when it is won, so run history, win streaks and unlocks only reflect runs played straight through.
    /// Off by default; changed only from the game's Settings > Mods screen (the dialog's checkbox is per rewind).
    /// </summary>
    public static bool CountRewoundRunsAsLosses
    {
        get => Values.CountRewoundRunsAsLosses;
        set
        {
            _values = Values with { CountRewoundRunsAsLosses = value };
            Save();
        }
    }

    /// <summary>
    /// When off, checkpoints are still recorded but every map shows none: no markers, no act paging, and clicking a
    /// node travels as in the unmodded game. On by default; toggled from the map screen or Settings > Mods.
    /// </summary>
    public static bool ShowCheckpoints
    {
        get => Values.ShowCheckpoints;
        set
        {
            _values = Values with { ShowCheckpoints = value };
            Save();
        }
    }

    private static (bool, bool) Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return (false, true);
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(FilePath));
            JsonElement root = document.RootElement;
            bool countAsLoss = root.TryGetProperty(CountRewoundRunsAsLossesKey, out JsonElement loss) && loss.ValueKind == JsonValueKind.True;
            bool show = !root.TryGetProperty(ShowCheckpointsKey, out JsonElement shown) || shown.ValueKind != JsonValueKind.False;
            return (countAsLoss, show);
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not read {FilePath}; using default settings: {e.Message}");
            return (false, true);
        }
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            using MemoryStream stream = new MemoryStream();
            using (Utf8JsonWriter writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();
                writer.WriteBoolean(CountRewoundRunsAsLossesKey, Values.CountRewoundRunsAsLosses);
                writer.WriteBoolean(ShowCheckpointsKey, Values.ShowCheckpoints);
                writer.WriteEndObject();
            }
            File.WriteAllBytes(FilePath, stream.ToArray());
            Log.Info($"[{UnDoFloorMod.Id}] Settings saved: {CountRewoundRunsAsLossesKey}={Values.CountRewoundRunsAsLosses}, {ShowCheckpointsKey}={Values.ShowCheckpoints}.");
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to save settings to {FilePath}:\n{e}");
        }
    }
}

/// <summary>
/// The loss rule is decided at each rewind: a rewind made with the dialog's "count as a loss" box ticked (it starts
/// from the Settings > Mods value) marks the run, in its checkpoint folder, as one to record as a loss. It does not
/// matter when the run started or what earlier rewinds did; once marked, the run stays marked.
/// </summary>
internal static class RewoundRuns
{
    private static readonly AccessTools.FieldRef<RunManager, long> StartTimeField =
        AccessTools.FieldRefAccess<RunManager, long>("_startTime");

    /// <summary>Called after every successful rewind.</summary>
    public static void OnRewound(long runStartTime, bool countAsLoss)
    {
        if (countAsLoss && !CheckpointStore.CountsAsLoss(runStartTime))
        {
            CheckpointStore.MarkCountsAsLoss(runStartTime);
            Log.Info($"[{UnDoFloorMod.Id}] Run {runStartTime} was rewound with 'count as a loss' ticked; it will be recorded as a loss.");
        }
    }

    /// <summary>True when the run in progress has been marked to be recorded as a loss.</summary>
    public static bool CurrentRunCountsAsLoss()
    {
        try
        {
            return CheckpointStore.CountsAsLoss(CurrentRunStartTime(RunManager.Instance));
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not read the run's loss marker: {e.Message}");
            return false;
        }
    }

    /// <summary>The StartTime of the run in progress (the id its checkpoints and history file are keyed by).</summary>
    public static long CurrentRunStartTime(RunManager runManager) => StartTimeField(runManager);
}

/// <summary>
/// RunManager.OnEnded(isVictory) is the one place a finished run is turned into progress, achievements, the run
/// history file and the metrics upload. Flipping isVictory here records the whole run as a loss everywhere at once;
/// the end-of-run screen reads the same history (RunManager.History.Win), so it shows the defeat screen too.
/// </summary>
[HarmonyPatch(typeof(RunManager), nameof(RunManager.OnEnded))]
internal static class RunManager_OnEnded_Patch
{
    private static void Prefix(RunManager __instance, ref bool isVictory)
    {
        if (!isVictory)
        {
            return;
        }
        try
        {
            if (__instance.HasRunEnded || __instance.NetService.Type != NetGameType.Singleplayer)
            {
                return;
            }
            long runStartTime = RewoundRuns.CurrentRunStartTime(__instance);
            if (!CheckpointStore.CountsAsLoss(runStartTime))
            {
                return;
            }
            isVictory = false;
            RewoundLossLedger.Add(runStartTime);
            Log.Info($"[{UnDoFloorMod.Id}] Run {runStartTime} was rewound; recording it as a loss.");
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Could not check whether the run was rewound; leaving the result alone:\n{e}");
        }
    }
}
