using Alloy.Engine.Graphics.Buffers;
using AlloyClient.Game;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Rendering;

/// <summary> Keeps the tiles of a grid of chunks on the GPU, they're only uploaded again when they change </summary>
public sealed class TileChunkRenderer {

    private const int TileVertices = 6;

    private readonly int _width; // in chunks
    private readonly int _height;
    private readonly int _topStart; // tops go after everything else

    private readonly StorageBuffer<TileData> _buffer;

    private readonly int[] _slotVersions;
    private readonly int[] _drawFirst;
    private readonly int[] _drawCount;
    private readonly int[] _topFirst;
    private readonly int[] _topCount;

    private int _topDraws;

    public TileChunkRenderer(int width, int height) {
        _width = width;
        _height = height;

        var slots = width * height;
        _topStart = slots * TileMap.ChunkRenderSize;
        _buffer = new StorageBuffer<TileData>(_topStart + slots * TileMap.ChunkArea);

        _slotVersions = new int[slots];
        _drawFirst = new int[slots];
        _drawCount = new int[slots];
        _topFirst = new int[slots];
        _topCount = new int[slots];
    }

    private int GetSlot(Vector2i coords) {
        return Mod(coords.X, _width) + Mod(coords.Y, _height) * _width;
        static int Mod(int value, int size) => (value % size + size) % size;
    }

    private int GetTopStart(int slot) => _topStart + slot * TileMap.ChunkArea;

    /// <param name="firstChunk"> The one at the top left </param>
    public void Draw(TileMap tiles, Vector2i firstChunk) {
        using var _ = AlloyTrace.Measure(ClientEvents.Tiles);
        _topDraws = 0;
        var draws = 0;
        var tileCount = 0;

        for (var i = 0; i < _slotVersions.Length; i++) {
            var coords = firstChunk + new Vector2i(i % _width, i / _width);
            if (!tiles.TryGetChunk(coords, out var chunk)) {
                continue;
            }

            var slot = GetSlot(coords);
            if (_slotVersions[slot] != chunk.Version) {
                Upload(slot, chunk);
            }

            if (chunk.RenderCount == 0) {
                continue;
            }

            _drawFirst[draws] = slot * TileMap.ChunkRenderSize * TileVertices;
            _drawCount[draws] = chunk.RenderCount * TileVertices;
            draws++;
            tileCount += chunk.RenderCount;

            if (chunk.TopCount > 0) {
                _topFirst[_topDraws] = GetTopStart(slot) * TileVertices;
                _topCount[_topDraws] = chunk.TopCount * TileVertices;
                _topDraws++;
            }
        }

        Render.DrawTileChunks(_buffer, _drawFirst.AsSpan(0, draws), _drawCount.AsSpan(0, draws), tileCount);
    }

    private void Upload(int slot, TileMap.TileChunk chunk) {
        using var _ = AlloyTrace.Measure(ClientEvents.UploadTiles);
        var data = chunk.BuildData();
        if (data.Length > 0) {
            _buffer.SetData(data, slot * TileMap.ChunkRenderSize);
        }

        if (chunk.TopCount > 0) {
            _buffer.SetData(chunk.Tops, GetTopStart(slot));
        }

        _slotVersions[slot] = chunk.Version;
    }

    /// <summary> What's over the entities, from the last <see cref="Draw"/> </summary>
    public void DrawTops() => Render.DrawTopChunks(_buffer, _topFirst.AsSpan(0, _topDraws), _topCount.AsSpan(0, _topDraws));

    public void Delete() => _buffer.Delete();
}
