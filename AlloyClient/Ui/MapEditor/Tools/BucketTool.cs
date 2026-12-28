using System.Collections.Generic;
using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> Fills everything that's connected and has the same as the tile that was clicked, or all of them while holding ctrl </summary>
public sealed class BucketTool(Editor editor) : Tool(editor) {

    public override ToolId Id => ToolId.Bucket;

    public override void Release(Vector2i tile, bool dragged) {
        if (!Map.CanEdit(tile) || !Brush.HasElement) {
            return;
        }

        var target = Map[tile].Get(Brush.DrawType);
        if (target == Brush.Element) {
            return;
        }

        var edit = new MapEditAction();
        if (Editor.IsCtrlDown) {
            FillAll(edit, target);
        } else {
            FillConnected(edit, target, tile);
        }

        Map.History.Record(edit);
    }

    private void FillAll(MapEditAction edit, ushort target) {
        var area = Map.Selection ?? Map.Bounds;
        for (var y = area.Y; y < area.Bottom; y++) {
            for (var x = area.X; x < area.Right; x++) {
                Fill(edit, target, new Vector2i(x, y));
            }
        }
    }

    private void FillConnected(MapEditAction edit, ushort target, Vector2i start) {
        // Whole rows at once, with every single tile this would take too much memory on big maps
        var pending = new Stack<Vector2i>();
        pending.Push(start);
        while (pending.TryPop(out var tile)) {
            if (!CanFill(tile)) { // another row got there first
                continue;
            }

            var left = tile.X;
            while (CanFill(new Vector2i(left - 1, tile.Y))) {
                left--;
            }

            var wasAbove = false;
            var wasBelow = false;
            for (var x = left; Fill(edit, target, new Vector2i(x, tile.Y)); x++) {
                AddRow(new Vector2i(x, tile.Y - 1), ref wasAbove);
                AddRow(new Vector2i(x, tile.Y + 1), ref wasBelow);
            }
        }

        return;

        bool CanFill(Vector2i tile) => Map.CanEdit(tile) && Map[tile].Get(Brush.DrawType) == target;

        // Only the first tile of each one is needed
        void AddRow(Vector2i tile, ref bool wasConnected) {
            var isConnected = CanFill(tile);
            if (isConnected && !wasConnected) {
                pending.Push(tile);
            }

            wasConnected = isConnected;
        }
    }

    private bool Fill(MapEditAction edit, ushort target, Vector2i tile) {
        if (!Map.CanEdit(tile)) {
            return false;
        }

        var data = Map[tile];
        if (data.Get(Brush.DrawType) != target) {
            return false;
        }

        edit.Set(Map, Map.GetIndex(tile), data.With(Brush.DrawType, Brush.Element));
        return true;
    }
}
