using System.Collections.Generic;
using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> Puts a few random tiles in the area of the brush. They're already known before clicking, so the preview is right </summary>
public sealed class ShapeTool(Editor editor) : Tool(editor) {

    private readonly List<Vector2i> _offsets = [];
    private int _size = -1; // of the brush when they were chosen
    private int _chance;

    public override ToolId Id => ToolId.Shape;
    public override bool HasSize => true;
    public override ToolPreview Preview => ToolPreview.Brush;

    private void ChooseOffsets() {
        _size = Brush.Size;
        _chance = Brush.Chance;
        _offsets.Clear();
        Brush.AddTiles(Vector2i.Zero, _offsets);

        var count = Math.Max(1, _offsets.Count * _chance / Brush.MaxChance);
        for (var i = 0; i < count; i++) {
            var other = Random.Shared.Next(i, _offsets.Count);
            (_offsets[i], _offsets[other]) = (_offsets[other], _offsets[i]);
        }

        _offsets.RemoveRange(count, _offsets.Count - count);
    }

    public override void AddPreviewTiles(Vector2i tile, List<Vector2i> tiles) {
        if (_size != Brush.Size || _chance != Brush.Chance) {
            ChooseOffsets();
        }

        foreach (var offset in _offsets) {
            tiles.Add(tile + offset);
        }
    }

    public override void Release(Vector2i tile, bool dragged) {
        if (!Map.CanEdit(tile)) {
            return;
        }

        var tiles = new List<Vector2i>();
        AddPreviewTiles(tile, tiles);

        var edit = new MapEditAction();
        foreach (var position in tiles) {
            if (Map.CanEdit(position)) {
                edit.Set(Map, Map.GetIndex(position), Brush.Paint(Map[position]));
            }
        }

        Map.History.Record(edit);
        ChooseOffsets();
    }
}
