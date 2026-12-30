using System.Collections.Generic;

namespace AlloyClient.Ui.MapEditor;

/// <summary>
/// Every different tile that a map has had. The map only has the ids of them, that takes a lot less memory.
/// Nothing is ever removed or changed, so other threads can read the ones they know about
/// </summary>
public sealed class TilePalette {

    public const int EmptyId = 0;

    private const int MaxCount = 1 << 24; // see TileGrid.Block

    private readonly Dictionary<MapTileData, int> _ids = [];
    private MapTileData[] _tiles = new MapTileData[64];
    private int _last;

    public int Count { get; private set; }

    public TilePalette() => GetId(MapTileData.Empty);

    public MapTileData this[int id] => _tiles[id];

    /// <summary> Adds it when it's a new one </summary>
    public int GetId(in MapTileData tile) {
        if (Count > 0 && _tiles[_last] == tile) { // most of the time it's the same as the one before
            return _last;
        }

        if (!_ids.TryGetValue(tile, out var id)) {
            if (Count == MaxCount) {
                throw new InvalidOperationException("The map has too many different tiles");
            }

            if (Count == _tiles.Length) {
                Array.Resize(ref _tiles, Count * 2);
            }

            id = Count;
            _tiles[id] = tile;
            _ids[tile] = id;
            Count++;
        }

        return _last = id;
    }
}
