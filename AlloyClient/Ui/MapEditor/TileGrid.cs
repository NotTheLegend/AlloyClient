namespace AlloyClient.Ui.MapEditor;

/// <summary>
/// The tiles of a map, in blocks that are only copied when they change while something else still uses them.
/// So a copy of the whole map takes almost no memory, and neither do the parts where nothing has been drawn yet
/// </summary>
public sealed class TileGrid {

    public const int BlockSize = 32;
    public const int BlockArea = BlockSize * BlockSize;

    /// <summary> The ids of its tiles. Two bytes are enough for almost every map, there's a third one for the others </summary>
    public sealed class Block {

        private readonly ushort[] _low;
        private byte[] _high;

        /// <summary> Something else has it too, so it can't change anymore </summary>
        public bool IsShared { get; internal set; }

        public Block() => _low = new ushort[BlockArea];

        private Block(Block other) {
            _low = (ushort[])other._low.Clone();
            _high = (byte[])other._high?.Clone();
        }

        public int this[int index] => _high == null ? _low[index] : _low[index] | _high[index] << 16;

        internal void Set(int index, int id) {
            _low[index] = (ushort)id;
            if (id > ushort.MaxValue) {
                _high ??= new byte[BlockArea];
            }

            if (_high != null) {
                _high[index] = (byte)(id >> 16);
            }
        }

        internal Block Clone() => new(this);
    }

    private static readonly Block EmptyBlock = new() { IsShared = true }; // the id of an empty tile is always 0

    public readonly int Width;
    public readonly int Height;
    public readonly TilePalette Palette;

    private readonly Block[] _blocks;
    private readonly int _columns; // of blocks

    public TileGrid(int width, int height, TilePalette palette = null) {
        Width = width;
        Height = height;
        Palette = palette ?? new TilePalette();
        _columns = (width - 1) / BlockSize + 1;
        _blocks = new Block[_columns * ((height - 1) / BlockSize + 1)];
        Array.Fill(_blocks, EmptyBlock);
    }

    public MapTileData this[int x, int y] => Palette[GetId(x, y)];

    public int GetId(int x, int y) => _blocks[GetBlockIndex(x, y)][GetIndexInBlock(x, y)];

    public void SetId(int x, int y, int id) {
        ref var block = ref _blocks[GetBlockIndex(x, y)];
        if (block.IsShared) {
            block = block.Clone();
        }

        block.Set(GetIndexInBlock(x, y), id);
    }

    #region Blocks

    public int GetBlockIndex(int x, int y) => y / BlockSize * _columns + x / BlockSize;

    private static int GetIndexInBlock(int x, int y) => y % BlockSize * BlockSize + x % BlockSize;

    public Vector2i GetBlockPosition(int index) => new Vector2i(index % _columns, index / _columns) * BlockSize;

    /// <summary> It stays how it is now, the grid gets another one when it changes </summary>
    public Block ShareBlock(int index) {
        var block = _blocks[index];
        block.IsShared = true;
        return block;
    }

    /// <param name="block"> Has to be a shared one </param>
    public void SetBlock(int index, Block block) => _blocks[index] = block;

    /// <summary> Won't change with this one, so it can be used on another thread </summary>
    public TileGrid Copy() => Copy(new TileRect(0, 0, Width, Height));

    /// <param name="area"> What's needed. Blocks that aren't in it are empty </param>
    public TileGrid Copy(TileRect area) {
        var copy = new TileGrid(Width, Height, Palette);
        for (var y = area.Y / BlockSize; y <= (area.Bottom - 1) / BlockSize; y++) {
            for (var x = area.X / BlockSize; x <= (area.Right - 1) / BlockSize; x++) {
                var index = y * _columns + x;
                copy._blocks[index] = ShareBlock(index);
            }
        }

        return copy;
    }

    #endregion
}
