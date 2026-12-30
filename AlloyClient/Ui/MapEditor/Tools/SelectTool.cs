using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> Selects an area, or moves the tiles of the one that's already selected </summary>
public sealed class SelectTool(Editor editor) : Tool(editor) {

    private Vector2i _start;
    private Vector2i _grabbed; // the part of the selection that stays under the mouse
    private bool _isMoving;
    private TileRect? _before;

    public override ToolId Id => ToolId.Select;

    public override void Press(Vector2i tile) {
        _start = tile;
        _before = Map.Selection;
        _isMoving = _before?.Contains(tile) == true;
        _grabbed = tile - (_before?.Position ?? tile);
    }

    public override void Drag(Vector2i tile) {
        if (_isMoving) {
            Editor.SelectionDrag.Move(Map, tile - _grabbed - Map.Selection!.Value.Position);
            return;
        }

        tile = Vector2i.Clamp(tile, Vector2i.Zero, new Vector2i(Map.Width - 1, Map.Height - 1));
        Map.Selection = TileRect.FromCorners(_start, tile);
    }

    public override void Release(Vector2i tile, bool dragged) {
        if (_isMoving) {
            Editor.SelectionDrag.Stop();
            return;
        }

        if (!dragged) { // a click selects a single tile, or gets rid of the selection
            Map.Selection = _before == null ? new TileRect(tile.X, tile.Y, 1, 1) : null;
        }

        if (Map.Selection != _before) {
            Map.History.Record(new MapSelectAction(_before, Map.Selection));
        }
    }
}
