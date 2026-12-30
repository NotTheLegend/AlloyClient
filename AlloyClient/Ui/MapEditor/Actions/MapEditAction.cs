using System.Collections.Generic;

namespace AlloyClient.Ui.MapEditor.Actions;

/// <summary>
/// Any amount of tiles that changed together, like a stroke of the brush or a cleared area.
/// Has the blocks of the map from before that. Undoing it exchanges them with the ones on the map, and doing it again exchanges them back
/// </summary>
public sealed class MapEditAction : MapAction {

    private readonly Dictionary<int, TileGrid.Block> _blocks = [];
    private int _lastBlock = -1;

    public override int Size => _blocks.Count * TileGrid.BlockArea;

    /// <summary> Changes the tile and remembers what it was </summary>
    public void Set(MapModel map, int index, in MapTileData data) {
        var position = map.GetPosition(index);
        SetId(map, position.X, position.Y, map.Tiles.Palette.GetId(data));
    }

    /// <param name="id"> From the palette of the map </param>
    public void SetId(MapModel map, int x, int y, int id) {
        var tiles = map.Tiles;
        if (tiles.GetId(x, y) == id) {
            return;
        }

        var block = tiles.GetBlockIndex(x, y);
        if (block != _lastBlock) {
            _lastBlock = block;
            if (!_blocks.ContainsKey(block)) {
                _blocks[block] = tiles.ShareBlock(block);
            }
        }

        map.SetId(x, y, id);
    }

    public override void Undo(MapModel map) => Exchange(map);

    public override void Redo(MapModel map) => Exchange(map);

    private void Exchange(MapModel map) {
        foreach (var index in new List<int>(_blocks.Keys)) {
            var current = map.Tiles.ShareBlock(index);
            map.SetBlock(index, _blocks[index]);
            _blocks[index] = current;
        }
    }
}
