using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor;

/// <summary> Tiles that were copied, they can go to another map </summary>
public sealed class Clipboard {

    private TileGrid _tiles;
    private TileRect _area; // the part of them that was copied

    /// <returns> False without a selection </returns>
    public bool Copy(MapModel map) {
        if (map.Selection is not { } area) {
            return false;
        }

        _tiles = map.Tiles.Copy(area);
        _area = area;
        return true;
    }

    /// <summary> What was pasted is selected afterwards </summary>
    /// <returns> False when it doesn't fit in the map </returns>
    public bool Paste(MapModel map, Vector2i position) {
        var area = _area with { X = position.X, Y = position.Y };
        if (_tiles == null || !map.Contains(position) || !map.Contains(new Vector2i(area.Right - 1, area.Bottom - 1))) {
            return false;
        }

        // The other map has different ids
        var palette = map.Tiles.Palette;
        int[] ids = null;
        if (palette != _tiles.Palette) {
            ids = new int[_tiles.Palette.Count];
            Array.Fill(ids, -1);
        }

        var edit = new MapEditAction();
        for (var y = 0; y < area.Height; y++) {
            for (var x = 0; x < area.Width; x++) {
                var id = _tiles.GetId(_area.X + x, _area.Y + y);
                if (ids != null) {
                    ref var newId = ref ids[id];
                    if (newId == -1) {
                        newId = palette.GetId(_tiles.Palette[id]);
                    }

                    id = newId;
                }

                edit.SetId(map, area.X + x, area.Y + y, id);
            }
        }

        map.History.Record(new MapActionSet(edit, new MapSelectAction(map.Selection, area)));
        map.Selection = area;
        return true;
    }
}
