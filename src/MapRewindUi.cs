using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Runs;

namespace StS2UnDoFloor;

/// <summary>
/// Lets the player left-click any map node that has a checkpoint to rewind to it, and marks those nodes with a dot.
/// Godot emits the gui_input signal (our handler) before calling the control's _GuiInput (the game's press logic),
/// so on a node that is both Travelable and has a checkpoint we open our dialog and, via a Harmony prefix on
/// NMapPoint.OnRelease, stop the game from also travelling. The dialog then offers "Travel here" for that case.
/// </summary>
public static class MapRewindUi
{
    private const string HookedMeta = "undofloor_hooked";
    internal const string MarkName = "UnDoFloorMark";

    /// <summary>The Mangled Tiara relic art: the only crown-shaped sprite the game ships, worn by boss nodes that have a checkpoint.</summary>
    private const string CrownTexturePath = "res://images/atlases/relic_atlas.sprites/mangled_tiara.tres";
    private const float CrownSize = 90f;
    private static readonly Color MarkColor = new Color(0.35f, 0.9f, 1f, 1f);

    private static readonly AccessTools.FieldRef<NMapScreen, Dictionary<MapCoord, NMapPoint>> MapPointsField =
        AccessTools.FieldRefAccess<NMapScreen, Dictionary<MapCoord, NMapPoint>>("_mapPointDictionary");

    private static readonly System.Reflection.MethodInfo OnReleaseMethod =
        AccessTools.Method(typeof(NMapPoint), "OnRelease");

    /// <summary>The open rewind dialog: a CanvasLayer holding a click-blocking backdrop and the panel.</summary>
    private static CanvasLayer? _dialog;

    /// <summary>Set while we deliberately forward a click to the game's travel logic from the dialog.</summary>
    private static bool _forwardingTravel;

    /// <summary>
    /// True when the game's own release handling for this node should be skipped because our dialog took the click.
    /// </summary>
    internal static bool ShouldInterceptRelease(NMapPoint point)
    {
        if (_forwardingTravel || !FloorRewinder.CanRewind())
        {
            return false;
        }
        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        return runState != null && FloorHistory.HasAny(ActBrowser.EffectiveActIndex(runState), point.Point.coord);
    }

    private static void TravelTo(NMapPoint point)
    {
        if (!GodotObject.IsInstanceValid(point))
        {
            return;
        }
        _forwardingTravel = true;
        try
        {
            // Runs the game's own travel checks (FTUE, drawing mode, on-screen) exactly as a plain click would.
            OnReleaseMethod.Invoke(point, null);
        }
        finally
        {
            _forwardingTravel = false;
        }
    }

    /// <summary>Called after the map screen reassigns node states; attaches the click hook to every node once.</summary>
    internal static void HookVisitedNodes(NMapScreen screen)
    {
        int hooked = 0;
        int traveled = 0;
        foreach (NMapPoint point in MapPointsField(screen).Values)
        {
            if (point.State == MapPointState.Traveled)
            {
                traveled++;
            }
            if (point.HasMeta(HookedMeta))
            {
                continue;
            }
            point.SetMeta(HookedMeta, true);
            NMapPoint captured = point;
            point.GuiInput += inputEvent => OnMapPointInput(captured, inputEvent);
            hooked++;
        }
        RefreshMarkers(screen);
        Log.Info($"[{UnDoFloorMod.Id}] Map nodes: {traveled} traveled, {hooked} newly hooked, {FloorHistory.Checkpoints.Count} checkpoints held.");
    }

    /// <summary>
    /// Gives every node of the displayed act that has a checkpoint a sky-blue outline, on the current path or not.
    /// Normal and ancient map points already carry an "Outline" TextureRect (the icon's outline sprite from the
    /// compressed atlas) that the game tints on hover; we clone it, tint the clone and leave the original alone so the
    /// game's hover tweens never fight ours. Boss nodes have no outline sprite and get a small dot instead.
    /// </summary>
    internal static void RefreshMarkers(NMapScreen screen)
    {
        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        if (runState == null || !GodotObject.IsInstanceValid(screen))
        {
            return;
        }
        int actIndex = ActBrowser.EffectiveActIndex(runState);
        foreach (NMapPoint point in MapPointsField(screen).Values)
        {
            bool has = FloorHistory.HasAny(actIndex, point.Point.coord);
            Node? existing = point.FindChild(MarkName, recursive: true, owned: false);
            if (has && existing == null)
            {
                AddMark(point);
            }
            else if (!has && existing != null)
            {
                existing.QueueFree();
            }
        }
    }

    internal static void AddMark(Control point)
    {
        if (point.FindChild("Outline", recursive: true, owned: false) is TextureRect { Texture: not null } outline)
        {
            TextureRect mark = (TextureRect)outline.Duplicate();
            mark.Name = MarkName;
            mark.Visible = true;
            mark.Modulate = MarkColor;
            mark.SelfModulate = Colors.White;
            mark.MouseFilter = Control.MouseFilterEnum.Ignore;
            // The outline sprites also carry interior highlight strokes (very visible on the big ancient nodes).
            // Drawing the clone behind its parent, the icon art, hides everything inside the silhouette and leaves
            // only the rim that sticks out past the icon.
            mark.ShowBehindParent = true;
            outline.GetParent().AddChild(mark);
            return;
        }
        // Boss nodes are Spine animations with no outline sprite: crown them instead.
        Texture2D? texture = ResourceLoader.Load<Texture2D>(CrownTexturePath, null, ResourceLoader.CacheMode.Reuse);
        if (texture == null)
        {
            Log.Warn($"[{UnDoFloorMod.Id}] Crown texture {CrownTexturePath} is not available; boss node left unmarked.");
            return;
        }
        TextureRect crown = new TextureRect
        {
            Name = MarkName,
            Texture = texture,
            Modulate = MarkColor,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            Size = new Vector2(CrownSize, CrownSize),
            // Sits on the top scale of the boss art (the art starts a little inside the rect), drawn over it.
            Position = new Vector2((point.Size.X - CrownSize) * 0.5f, -20f)
            // No ZIndex: it is absolute within the canvas layer and would float above overlays such as the pause menu.
        };
        point.AddChild(crown);
    }

    private static void OnMapPointInput(NMapPoint point, InputEvent inputEvent)
    {
        // Left button only: the right button is the map's drawing/erasing tool.
        if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } mouse)
        {
            return;
        }
        Log.Info($"[{UnDoFloorMod.Id}] Map node clicked ({mouse.ButtonIndex}): {point.Point.coord} state={point.State} canRewind={FloorRewinder.CanRewind()}.");
        if (!FloorRewinder.CanRewind())
        {
            return;
        }
        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        if (runState == null)
        {
            return;
        }
        int actIndex = ActBrowser.EffectiveActIndex(runState);
        List<FloorCheckpoint> checkpoints = FloorHistory.ForCoord(actIndex, point.Point.coord).ToList();
        if (checkpoints.Count == 0)
        {
            Log.Info($"[{UnDoFloorMod.Id}] No checkpoint for {point.Point.coord}; nothing to rewind to.");
            return;
        }
        bool onCurrentPath = ActBrowser.ViewedActIndex == null && runState.VisitedMapCoords.Contains(point.Point.coord);
        point.AcceptEvent();
        // The click also meant "go here" in the game when the node is a travel choice; keep that reachable.
        System.Action? travel = point.IsEnabled ? () => TravelTo(point) : null;
        ShowDialog(point.Point.coord, point.Point.PointType, checkpoints, onCurrentPath, travel, ModText.KeepResult);
    }

    /// <summary>
    /// The rewind dialog, shared by the map screen and the Blitz top-bar map. <paramref name="travel"/> adds a
    /// "Travel here" button; <paramref name="keepResultLabel"/> names the Completed restore point.
    /// </summary>
    internal static void ShowDialog(MapCoord coord, MapPointType pointType, List<FloorCheckpoint> checkpoints, bool onCurrentPath,
        System.Action? travel, string keepResultLabel)
    {
        NGame? game = NGame.Instance;
        if (game == null)
        {
            return;
        }
        CloseDialog();

        int floor = coord.row + 1;
        int actNumber = checkpoints[0].ActIndex + 1;

        // Plain controls on their own canvas layer, not an AcceptDialog: a dialog is a Window, and even an embedded
        // Window takes focus from the main window. The Android launcher treats that focus-out as the app going to the
        // background and pauses the SceneTree, so the dialog's buttons never fired there (seen 2026-09-30).
        CanvasLayer layer = new CanvasLayer { Name = "UnDoFloorDialog", Layer = 128 };
        ColorRect backdrop = new ColorRect
        {
            Color = new Color(0f, 0f, 0f, 0.6f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(backdrop);

        PanelContainer panel = new PanelContainer();
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        MarginContainer margin = new MarginContainer();
        foreach (string side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
        {
            margin.AddThemeConstantOverride(side, 32);
        }
        VBoxContainer column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 20);

        Label title = new Label
        {
            Text = ModText.DialogTitle(actNumber, floor, pointType),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 34);
        Label body = new Label
        {
            Text = onCurrentPath ? ModText.RewindBody(actNumber, floor) : ModText.JumpBody(actNumber, floor),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(760f, 0f)
        };
        body.AddThemeFontSizeOverride("font_size", 26);

        // The run's standing under the loss rule. Already marked: just say so. Otherwise a per-rewind checkbox that starts
        // from the Settings > Mods value and never writes back to it, with a warning line while it is ticked.
        bool alreadyLoss = RewoundRuns.CurrentRunCountsAsLoss();
        Label status = new Label { HorizontalAlignment = HorizontalAlignment.Center, Modulate = WarningColor };
        status.AddThemeFontSizeOverride("font_size", 24);
        CheckBox? countAsLoss = null;
        if (alreadyLoss)
        {
            status.Text = ModText.RunCountsAsLoss;
        }
        else
        {
            countAsLoss = ModSettingsUi.CreateToggle(ModText.CountThisRun, 22, ModSettings.CountRewoundRunsAsLosses, onToggled: null);
            countAsLoss.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
            CheckBox box = countAsLoss;
            void UpdateStatus()
            {
                status.Text = box.ButtonPressed ? ModText.RewindCountsAsLoss : "";
                status.Visible = status.Text.Length > 0;
            }
            countAsLoss.Toggled += _ => UpdateStatus();
            UpdateStatus();
        }

        // Per rewind, off by default: abandoned timelines are kept unless the player asks to erase them.
        CheckBox discardLater = ModSettingsUi.CreateToggle(ModText.DiscardLater, 22, false, onToggled: null);
        discardLater.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        // The body's second line promises the later floors stay; drop it while they are about to be erased.
        string fullBody = body.Text;
        discardLater.Toggled += erase => body.Text = erase ? fullBody.Split('\n')[0] : fullBody;

        HBoxContainer buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 16);
        buttons.AddChild(MakeButton(ModText.Cancel, CloseDialog));
        if (travel != null)
        {
            buttons.AddChild(MakeButton(ModText.TravelHere, () =>
            {
                CloseDialog();
                travel();
            }));
        }
        foreach (FloorCheckpoint checkpoint in checkpoints)
        {
            FloorCheckpoint chosen = checkpoint;
            string label = chosen.Kind == CheckpointKind.Entered ? ModText.RedoFloor : keepResultLabel;
            buttons.AddChild(MakeButton(label, () =>
            {
                CloseDialog();
                bool loss = countAsLoss?.ButtonPressed ?? false;
                TaskHelper.RunSafely(FloorRewinder.RewindTo(chosen, loss, discardLater.ButtonPressed));
            }));
        }

        column.AddChild(title);
        column.AddChild(body);
        column.AddChild(buttons);
        column.AddChild(status);
        column.AddChild(discardLater);
        if (countAsLoss != null)
        {
            column.AddChild(countAsLoss);
        }
        margin.AddChild(column);
        panel.AddChild(margin);
        backdrop.AddChild(panel);

        _dialog = layer;
        game.AddChild(layer);
    }

    private static readonly Color WarningColor = new Color(1f, 0.62f, 0.35f, 1f);

    /// <summary>A 28px box: an outline, filled sky-blue when checked.</summary>
    internal static ImageTexture CheckIcon(bool isChecked)
    {
        const int size = 28;
        const int border = 3;
        Image image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        image.Fill(new Color(0f, 0f, 0f, 0f));
        Color edge = new Color(0.9f, 0.9f, 0.9f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onEdge = x < border || y < border || x >= size - border || y >= size - border;
                bool inFill = isChecked && x >= border + 3 && y >= border + 3 && x < size - border - 3 && y < size - border - 3;
                if (onEdge)
                {
                    image.SetPixel(x, y, edge);
                }
                else if (inFill)
                {
                    image.SetPixel(x, y, MarkColor);
                }
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static Button MakeButton(string text, System.Action onPressed)
    {
        Button button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.AddThemeFontSizeOverride("font_size", 26);
        button.AddThemeConstantOverride("h_separation", 12);
        button.CustomMinimumSize = new Vector2(0f, 64f);
        button.Pressed += onPressed;
        return button;
    }

    internal static void CloseDialog()
    {
        if (_dialog != null && GodotObject.IsInstanceValid(_dialog))
        {
            _dialog.QueueFree();
        }
        _dialog = null;
    }
}

/// <summary>Skips the game's travel-on-release when our dialog has taken the click (see ShouldInterceptRelease).</summary>
[HarmonyPatch(typeof(NMapPoint), "OnRelease")]
internal static class NMapPoint_OnRelease_Patch
{
    private static bool Prefix(NMapPoint __instance)
    {
        try
        {
            return !MapRewindUi.ShouldInterceptRelease(__instance);
        }
        catch (System.Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] OnRelease intercept failed; letting the game handle the click:\n{e}");
            return true;
        }
    }
}

[HarmonyPatch(typeof(NMapScreen), "RecalculateTravelability")]
internal static class NMapScreen_RecalculateTravelability_Patch
{
    private static void Postfix(NMapScreen __instance)
    {
        if (ActBrowser.IsSwapping)
        {
            // ActBrowser assigns its own node states right after this; it also hooks the nodes itself.
            return;
        }
        try
        {
            MapRewindUi.HookVisitedNodes(__instance);
            ActBrowser.EnsureInstalled(__instance);
        }
        catch (System.Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to hook map nodes:\n{e}");
        }
    }
}
