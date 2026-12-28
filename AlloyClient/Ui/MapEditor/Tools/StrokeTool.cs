using System.Collections.Generic;
using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> Changes everything the brush touches, all of it is undone together </summary>
public abstract class StrokeTool(Editor editor) : Tool(editor) {

    private readonly List<Vector2i> _tiles = [];
    private MapEditAction _stroke;

    public override bool HasSize => true;
    public override bool NeedsEveryTile => true;

    protected abstract MapTileData Change(in MapTileData tile);

    public override void AddPreviewTiles(Vector2i tile, List<Vector2i> tiles) => Brush.AddTiles(tile, tiles);

    public override void Press(Vector2i tile) {
        _stroke = new MapEditAction();
        Drag(tile);
    }

    public override void Drag(Vector2i tile) {
        if (_stroke == null || !Map.CanEdit(tile)) {
            return;
        }

        _tiles.Clear();
        Brush.AddTiles(tile, _tiles);
        foreach (var position in _tiles) {
            if (Map.CanEdit(position)) {
                var index = Map.GetIndex(position);
                _stroke.Set(Map, index, Change(Map[index]));
            }
        }
    }

    public override void Release(Vector2i tile, bool dragged) {
        if (_stroke != null) {
            Map.History.Record(_stroke);
            _stroke = null;
        }
    }
}
