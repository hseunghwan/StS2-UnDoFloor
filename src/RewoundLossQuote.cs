using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MegaCrit.Sts2.Core.Runs;

namespace StS2UnDoFloor;

/// <summary>
/// A run the mod recorded as a loss has no real cause of death: the game fills "killed by" from the last combat room,
/// which is the boss the player just beat, so its end screen and run history would say that boss won. The run ids the
/// mod flipped are kept in a small ledger (one StartTime per line, next to settings.json, never pruned) and, for those
/// runs, the death quote on the end-of-run screen and in run history is replaced with the mod's own line.
/// </summary>
internal static class RewoundLossLedger
{
    private static readonly string FilePath = Path.Combine(OS.GetUserDataDir(), "mod_configs", UnDoFloorMod.Id, "rewound_losses.txt");

    private static HashSet<long>? _runs;

    public static void Add(long runStartTime)
    {
        try
        {
            if (Load().Add(runStartTime))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.AppendAllText(FilePath, runStartTime + "\n");
            }
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not record run {runStartTime} in the rewound-loss ledger: {e.Message}");
        }
    }

    public static bool Contains(long runStartTime)
    {
        try
        {
            return Load().Contains(runStartTime);
        }
        catch (Exception e)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Could not read the rewound-loss ledger: {e.Message}");
            return false;
        }
    }

    private static HashSet<long> Load()
    {
        if (_runs != null)
        {
            return _runs;
        }
        _runs = new HashSet<long>();
        if (File.Exists(FilePath))
        {
            foreach (string line in File.ReadAllLines(FilePath))
            {
                if (long.TryParse(line.Trim(), out long run))
                {
                    _runs.Add(run);
                }
            }
        }
        return _runs;
    }

    /// <summary>The mod's line, wrapped in the game's own quote marks.</summary>
    public static string Quote()
    {
        return new LocString("game_over_screen", "ENCOUNTER_QUOTE_LEFT").GetRawText()
            + ModText.RecordedAsLossQuote
            + new LocString("game_over_screen", "ENCOUNTER_QUOTE_RIGHT").GetRawText();
    }
}

/// <summary>End-of-run screen: NGameOverScreen takes its quote from this helper.</summary>
[HarmonyPatch(typeof(NRunHistory), nameof(NRunHistory.GetDeathQuote))]
internal static class NRunHistory_GetDeathQuote_Patch
{
    private static void Postfix(RunHistory history, ref string __result)
    {
        try
        {
            if (!history.Win && RewoundLossLedger.Contains(history.StartTime))
            {
                __result = RewoundLossLedger.Quote();
            }
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Could not replace the death quote:\n{e}");
        }
    }
}

/// <summary>Run history screen: it builds the same quote itself, into a private label.</summary>
[HarmonyPatch(typeof(NRunHistory), "LoadDeathQuote")]
internal static class NRunHistory_LoadDeathQuote_Patch
{
    private static readonly AccessTools.FieldRef<NRunHistory, MegaCrit.Sts2.addons.mega_text.MegaRichTextLabel> LabelField =
        AccessTools.FieldRefAccess<NRunHistory, MegaCrit.Sts2.addons.mega_text.MegaRichTextLabel>("_deathQuoteLabel");

    private static void Postfix(NRunHistory __instance, RunHistory history)
    {
        try
        {
            if (!history.Win && RewoundLossLedger.Contains(history.StartTime))
            {
                LabelField(__instance).Text = RewoundLossLedger.Quote();
            }
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Could not replace the run history quote:\n{e}");
        }
    }
}
