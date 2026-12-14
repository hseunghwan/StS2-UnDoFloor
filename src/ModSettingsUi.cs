using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Screens.ModdingScreen;

namespace StS2UnDoFloor;

/// <summary>
/// The mod's settings live on the game's own Settings > Mods screen: selecting this mod in the list fills the info
/// panel on the right (NModInfoContainer.Fill), and a settings block is appended under the description. Selecting
/// another mod, or leaving the screen (Clear), removes it again.
/// </summary>
internal static class ModSettingsUi
{
    private const string PanelName = "UnDoFloorSettings";

    internal static void OnFilled(NModInfoContainer container, Mod mod)
    {
        Remove(container);
        if (mod.manifest?.id != UnDoFloorMod.Id)
        {
            return;
        }

        VBoxContainer panel = new VBoxContainer { Name = PanelName };
        panel.AddThemeConstantOverride("separation", 8);
        // Bottom of the info panel, under the description text.
        panel.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        panel.OffsetLeft = 24f;
        panel.OffsetRight = -24f;
        panel.OffsetTop = -150f;
        panel.OffsetBottom = -24f;
        panel.GrowVertical = Control.GrowDirection.Begin;

        panel.AddChild(CreateToggle(ModText.CountAsLoss, 26, ModSettings.CountRewoundRunsAsLosses, pressed => ModSettings.CountRewoundRunsAsLosses = pressed));
        panel.AddChild(CreateNote(20));
        panel.AddChild(CreateToggle(ModText.ShowCheckpoints, 26, FloorHistory.Shown, pressed => FloorHistory.Shown = pressed));
        container.AddChild(panel);
    }

    /// <summary>
    /// A checkbox in the mod's style. <paramref name="onToggled"/> saves a setting; the rewind dialog's per-rewind boxes
    /// pass null and read the box when a button is pressed.
    /// </summary>
    internal static CheckBox CreateToggle(string text, int fontSize, bool initial, Action<bool>? onToggled)
    {
        CheckBox toggle = new CheckBox
        {
            Text = text,
            ButtonPressed = initial,
            FocusMode = Control.FocusModeEnum.None
        };
        toggle.AddThemeFontSizeOverride("font_size", fontSize);
        // The theme's check icons are a few pixels wide at 1440p; draw our own at the text's size.
        toggle.AddThemeIconOverride("checked", MapRewindUi.CheckIcon(true));
        toggle.AddThemeIconOverride("unchecked", MapRewindUi.CheckIcon(false));
        toggle.AddThemeConstantOverride("h_separation", 12);
        if (onToggled != null)
        {
            toggle.Toggled += pressed => onToggled(pressed);
        }
        return toggle;
    }

    /// <summary>The explanation under the checkbox on Settings > Mods.</summary>
    internal static Label CreateNote(int fontSize)
    {
        Label note = new Label
        {
            Text = ModText.SettingNote,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Modulate = new Color(1f, 1f, 1f, 0.75f)
        };
        note.AddThemeFontSizeOverride("font_size", fontSize);
        return note;
    }

    internal static void Remove(NModInfoContainer container)
    {
        if (container.GetNodeOrNull(PanelName) is Node existing)
        {
            container.RemoveChild(existing);
            existing.QueueFree();
        }
    }
}

[HarmonyPatch(typeof(NModInfoContainer), nameof(NModInfoContainer.Fill))]
internal static class NModInfoContainer_Fill_Patch
{
    private static void Postfix(NModInfoContainer __instance, Mod mod)
    {
        try
        {
            ModSettingsUi.OnFilled(__instance, mod);
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to show the mod settings:\n{e}");
        }
    }
}

[HarmonyPatch(typeof(NModInfoContainer), nameof(NModInfoContainer.Clear))]
internal static class NModInfoContainer_Clear_Patch
{
    private static void Postfix(NModInfoContainer __instance)
    {
        try
        {
            ModSettingsUi.Remove(__instance);
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to remove the mod settings:\n{e}");
        }
    }
}
