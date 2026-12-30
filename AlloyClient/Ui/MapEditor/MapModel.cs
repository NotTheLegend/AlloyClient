using System.Collections.Generic;

namespace AlloyClient.Ui.MapEditor;

/// <summary> A map that's open in the editor </summary>
public sealed class MapModel {

    private const int TileMemory = 3; // bytes, a bit more than what they need. The colors are on the GPU

    private const int MaxChanges = 1 << 16; // from here on it's faster to look at all of them again

    public string Name;
    public string Path; // null until it's saved
    public int Width => Tiles.Width;
    public int Height => Tiles.Height;

    /// <summary> Only the map itself can change them </summary>
    public TileGrid Tiles { get; private set; }

    public TileRect? Selection;
    public readonly MapHistory History;

    public bool IsUnsaved;
    public bool IsAutosavePending; // changed since the last one

    // Where the camera was the last time it was open
    public Vector2 ViewCenter;
    public int Zoom = EditorCamera.DefaultZoom;
    public float Angle;
    public int Turns; // where the angle is going, in steps of the camera

    /// <summary> Indices of the tiles that changed since the renderer looked at them. Can have the same one more than once </summary>
    public readonly List<int> Changes = [];
    public bool HasTooManyChanges { get; private set; } // to list them

    /// <summary> Everything that changed is in it, null for nothing </summary>
    public TileRect? ChangedArea { get; private set; }

    public TileRect Bounds => new(0, 0, Width, Height);

    public MapModel(string name, int width, int height) : this(name, new TileGrid(width, height)) { }

    /// <param name="tiles"> It keeps using this one </param>
    public MapModel(string name, TileGrid tiles) {
        Name = name;
        Tiles = tiles;
        History = new MapHistory(this);
        ViewCenter = new Vector2(Width / 2f, Height / 2f);
    }

    /// <summary> Any size is fine as long as there's memory for it </summary>
    /// <returns> What's wrong with it, null for nothing </returns>
    public static string GetSizeError(int width, int height) {
        if (width < 1 || height < 1) {
            return "The width and height have to be at least 1";
        }

        var tiles = (long)width * height;
        var memory = GC.GetGCMemoryInfo();
        return tiles > Array.MaxLength || tiles * TileMemory > memory.TotalAvailableMemoryBytes - memory.MemoryLoadBytes ? $"There isn't enough memory for a map of {width}x{height}" : null;
    }

    public MapTileData this[int index] => this[GetPosition(index)];

    public MapTileData this[Vector2i tile] => Tiles[tile.X, tile.Y];

    public int GetIndex(Vector2i tile) => tile.Y * Width + tile.X;

    public Vector2i GetPosition(int index) => new(index % Width, index / Width);

    public bool Contains(Vector2i tile) => tile.X >= 0 && tile.X < Width && tile.Y >= 0 && tile.Y < Height;

    /// <summary> Nothing outside of the selection changes while there's one </summary>
    public bool CanEdit(Vector2i tile) => Contains(tile) && Selection?.Contains(tile) != false;

    /// <summary> This isn't recorded, see <see cref="Actions.MapEditAction"/> </summary>
    public void SetId(int x, int y, int id) {
        Tiles.SetId(x, y, id);
        OnChanged(x, y);
    }

    /// <summary> Same, for all of the tiles in it </summary>
    public void SetBlock(int index, TileGrid.Block block) {
        var before = Tiles.ShareBlock(index);
        Tiles.SetBlock(index, block);
        var position = Tiles.GetBlockPosition(index);
        for (var i = 0; i < TileGrid.BlockArea; i++) {
            if (before[i] != block[i]) {
                OnChanged(position.X + i % TileGrid.BlockSize, position.Y + i / TileGrid.BlockSize);
            }
        }
    }

    private void OnChanged(int x, int y) {
        IsUnsaved = IsAutosavePending = true;

        if (ChangedArea is not { } area) {
            ChangedArea = new TileRect(x, y, 1, 1);
        } else if (!area.Contains(new Vector2i(x, y))) {
            var left = Math.Min(area.X, x);
            var top = Math.Min(area.Y, y);
            ChangedArea = new TileRect(left, top, Math.Max(area.Right, x + 1) - left, Math.Max(area.Bottom, y + 1) - top);
        }

        if (Changes.Count < MaxChanges) {
            Changes.Add(y * Width + x);
        } else {
            HasTooManyChanges = true;
        }
    }

    public void ClearChanges() {
        Changes.Clear();
        HasTooManyChanges = false;
        ChangedArea = null;
    }

    /// <summary> Everything stays in the center. Can't be undone </summary>
    public void Resize(int width, int height) {
        var tiles = new TileGrid(width, height, Tiles.Palette);
        var offset = new Vector2i((width - Width) / 2, (height - Height) / 2);
        for (var y = Math.Max(0, -offset.Y); y < Height && y + offset.Y < height; y++) {
            for (var x = Math.Max(0, -offset.X); x < Width && x + offset.X < width; x++) {
                var id = Tiles.GetId(x, y);
                if (id != TilePalette.EmptyId) { // it already is
                    tiles.SetId(x + offset.X, y + offset.Y, id);
                }
            }
        }

        Tiles = tiles;
        ViewCenter += offset;
        Selection = null;
        History.Clear();
        ClearChanges();
        IsUnsaved = IsAutosavePending = true;
    }
}
