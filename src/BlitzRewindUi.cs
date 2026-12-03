using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace StS2UnDoFloor;

/// <summary>
/// Blitz mode has no map screen: its map is one straight line of nodes in the top bar (NBlitzTopBarMap), the top-bar
/// map button is hidden and disabled, and the run advances to the next node by itself. So in Blitz the rewind entry
/// point is that strip: nodes with a restore point get the same sky-blue outline, and left-clicking one opens the same
/// dialog the map screen uses. Run saves, checkpoints and the reload are the same as in a normal run.
/// </summary>
internal static class BlitzRewindUi
{
    private const string HookedMeta = "undofloor_blitz_hooked";
    private static readonly Color MarkColor = new Color(0.35f, 0.9f, 1f, 1f);

    private static bool _subscribed;

    /// <summary>Called after the strip rebuilds its nodes (new act, loaded run, rewind).</summary>
    internal static void OnMapBuilt(NBlitzTopBarMap map)
    {
        if (!_subscribed)
        {
            _subscribed = true;
            FloorHistory.Changed += RefreshCurrent;
        }
        foreach (NBlitzTopBarMapPoint point in map.MapPoints)
        {
            if (point.HasMeta(HookedMeta))
            {
                continue;
            }
            point.SetMeta(HookedMeta, true);
            NBlitzTopBarMapPoint captured = point;
            point.GuiInput += inputEvent => OnPointInput(captured, inputEvent);
            if (!point.IsNodeReady())
            {
                // The node sets its icon and outline textures in _Ready; mark it once that has run.
                point.Ready += () => RefreshPoint(captured);
            }
        }
        RefreshMarkers(map);
        Log.Info($"[{UnDoFloorMod.Id}] Blitz top-bar map hooked: {map.MapPoints.Count} nodes, {FloorHistory.Checkpoints.Count} checkpoints held.");
    }

    private static void RefreshCurrent()
    {
        NBlitzTopBarMap? map = NRun.Instance?.GlobalUi?.TopBar?.BlitzMap;
        if (map != null && GodotObject.IsInstanceValid(map))
        {
            RefreshMarkers(map);
        }
    }

    private static void RefreshMarkers(NBlitzTopBarMap map)
    {
        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        if (runState == null || runState.GameMode != GameMode.Blitz)
        {
            return;
        }
        foreach (NBlitzTopBarMapPoint point in map.MapPoints)
        {
            RefreshPoint(point);
        }
    }

    private static void RefreshPoint(NBlitzTopBarMapPoint point)
    {
        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        if (runState == null || runState.GameMode != GameMode.Blitz)
        {
            return;
        }
        if (!GodotObject.IsInstanceValid(point) || !point.IsNodeReady())
        {
            return;
        }
        bool has = FloorHistory.HasAny(runState.CurrentActIndex, point.Point.coord);
        Node? existing = point.FindChild(MapRewindUi.MarkName, recursive: true, owned: false);
        if (has && existing == null)
        {
            AddMark(point);
        }
        else if (!has && existing != null)
        {
            existing.QueueFree();
        }
    }

    /// <summary>
    /// Every strip node has an "Outline" sprite (boss and ancient included), so the outline clone used on the map
    /// screen works for all of them; a node whose outline texture is missing gets a small dot instead.
    /// </summary>
    private static void AddMark(NBlitzTopBarMapPoint point)
    {
        if (point.FindChild("Outline", recursive: true, owned: false) is TextureRect { Texture: not null } outline)
        {
            // The strip's outline sprite is no bigger than its icon, so a clone drawn behind the icon (as on the map
            // screen) would be hidden; the clone is enlarged around the icon's centre so a sky-blue rim shows.
            TextureRect mark = (TextureRect)outline.Duplicate();
            mark.Name = MapRewindUi.MarkName;
            mark.Visible = true;
            mark.Modulate = MarkColor;
            mark.SelfModulate = Colors.White;
            mark.MouseFilter = Control.MouseFilterEnum.Ignore;
            mark.ShowBehindParent = false;
            // The outline is nested in the icon (60px, offset -10 inside a 40px node) and stretched by full-rect
            // anchors; the clone gets plain top-left anchors and the outline's rect in node coordinates, otherwise
            // it would shrink to the 40px node and vanish behind the icon. Drawn first in the node, under the icon.
            Vector2 offset = Vector2.Zero;
            for (Node? n = outline; n != null && n != point; n = n.GetParent())
            {
                if (n is Control c)
                {
                    offset += c.Position;
                }
            }
            Rect2 rect = new Rect2(offset, outline.Size);
            mark.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            point.AddChild(mark);
            mark.Position = rect.Position;
            mark.Size = rect.Size;
            mark.PivotOffset = rect.Size * 0.5f;
            mark.Scale = new Vector2(1.3f, 1.3f);
            point.MoveChild(mark, 0);
            return;
        }
        const float dot = 10f;
        ColorRect dotMark = new ColorRect
        {
            Name = MapRewindUi.MarkName,
            Color = MarkColor,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Size = new Vector2(dot, dot),
            Position = new Vector2((point.Size.X - dot) * 0.5f, point.Size.Y + 2f)
        };
        point.AddChild(dotMark);
    }

    private static void OnPointInput(NBlitzTopBarMapPoint point, InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false })
        {
            return;
        }
        if (!FloorRewinder.CanRewind())
        {
            return;
        }
        RunState? runState = RunManager.Instance.DebugOnlyGetState();
        if (runState == null || runState.GameMode != GameMode.Blitz)
        {
            return;
        }
        MapCoord coord = point.Point.coord;
        List<FloorCheckpoint> checkpoints = FloorHistory.ForCoord(runState.CurrentActIndex, coord).ToList();
        Log.Info($"[{UnDoFloorMod.Id}] Blitz node clicked: {coord}, {checkpoints.Count} checkpoints.");
        if (checkpoints.Count == 0)
        {
            return;
        }
        point.AcceptEvent();
        bool onCurrentPath = runState.VisitedMapCoords.Contains(coord);
        MapRewindUi.ShowDialog(coord, point.Point.PointType, checkpoints, onCurrentPath, travel: null, ModText.KeepResultBlitz);
    }
}

[HarmonyPatch(typeof(NBlitzTopBarMap), "SetMap")]
internal static class NBlitzTopBarMap_SetMap_Patch
{
    private static void Postfix(NBlitzTopBarMap __instance)
    {
        try
        {
            BlitzRewindUi.OnMapBuilt(__instance);
        }
        catch (Exception e)
        {
            Log.Error($"[{UnDoFloorMod.Id}] Failed to hook the Blitz top-bar map:\n{e}");
        }
    }
}
