using System.Collections.Generic;
using Alloy.Engine.Graphics;

namespace AlloyClient.Game.Components;

// Explored tile colors, stored per chunk. The texture repeats, world tile (x, y) lives at (x mod Size, y mod Size),
// so any map size or negative coords work as long as the minimap shows less than Size tiles across.
public static class MinimapTexture {

    public const int Size = 4096;
    public const int ChunkSize = TileMap.ChunkSize;
    public const int MaxView = Size - ChunkSize; // keeps every visible chunk in its own slot

    private const int Slots = Size / ChunkSize;
    private static readonly Vector2i NoChunk = new(int.MinValue);
    private static readonly Color[] Unexplored = CreateChunk();

    public static bool IsPaused; // while nothing shows it

    private static Texture _texture;

    private static readonly Dictionary<Vector2i, Color[]> Chunks = [];
    private static readonly HashSet<Vector2i> DirtyChunks = [];
    private static readonly Vector2i[] SlotChunk = new Vector2i[Slots * Slots]; // which world chunk each texture slot holds
    private static readonly bool[] SlotExplored = new bool[Slots * Slots]; // unexplored slots are already black, no upload needed

    private static Vector2 _viewCenter;
    private static float _viewRadius;

    public static void Init(out Texture texture) {
        _texture = texture = new Texture(Size, Size);
        ClearData();
    }

    public static void ClearData() {
        Chunks.Clear();
        DirtyChunks.Clear();
        Array.Fill(SlotChunk, NoChunk);
        Array.Clear(SlotExplored);
        _texture.Clear(Color.Black);
    }

    public static void UncoverTile(int x, int y, Color color) {
        if (IsPaused) {
            return;
        }

        if (color.A == 0) { // invisible tiles, like the gaps in sprite worlds. Looks like it hasn't been explored
            color = Color.Black;
        }

        var chunkId = new Vector2i(FloorDiv(x), FloorDiv(y));
        if (!Chunks.TryGetValue(chunkId, out var chunk)) {
            Chunks[chunkId] = chunk = CreateChunk();
        }

        ref var pixel = ref chunk[(y - chunkId.Y * ChunkSize) * ChunkSize + x - chunkId.X * ChunkSize];
        if (pixel != color) {
            pixel = color;
            DirtyChunks.Add(chunkId);
        }
    }

    // Area the minimap shows, in tiles
    public static void SetView(Vector2 center, float radius) {
        _viewCenter = center;
        _viewRadius = Math.Min(radius, MaxView / 2f);
    }

    public static void PreDrawUpdate() {
        foreach (var chunkId in DirtyChunks) {
            Upload(chunkId);
        }

        DirtyChunks.Clear();

        var min = new Vector2i(FloorDiv((int)MathF.Floor(_viewCenter.X - _viewRadius)), FloorDiv((int)MathF.Floor(_viewCenter.Y - _viewRadius)));
        var max = new Vector2i(FloorDiv((int)MathF.Floor(_viewCenter.X + _viewRadius)), FloorDiv((int)MathF.Floor(_viewCenter.Y + _viewRadius)));

        for (var y = min.Y; y <= max.Y; y++) {
            for (var x = min.X; x <= max.X; x++) {
                var chunkId = new Vector2i(x, y);
                var slot = SlotIndex(chunkId);
                if (SlotChunk[slot] == chunkId) {
                    continue;
                }

                if (Chunks.ContainsKey(chunkId) || SlotExplored[slot]) {
                    Upload(chunkId);
                } else {
                    SlotChunk[slot] = chunkId;
                }
            }
        }
    }

    private static void Upload(Vector2i chunkId) {
        using var _ = AlloyTrace.Measure(ClientEvents.UploadMinimap);
        var slot = SlotIndex(chunkId);
        SlotChunk[slot] = chunkId;

        var explored = Chunks.TryGetValue(chunkId, out var chunk);
        SlotExplored[slot] = explored;

        var data = explored ? chunk : Unexplored;
        _texture.SetData(data, new Vector4i(slot % Slots * ChunkSize, slot / Slots * ChunkSize, ChunkSize, ChunkSize));
    }

    private static int SlotIndex(Vector2i chunkId) => Mod(chunkId.Y) * Slots + Mod(chunkId.X);

    private static int Mod(int chunk) => ((chunk % Slots) + Slots) % Slots;

    private static int FloorDiv(int tile) => (int)MathF.Floor(tile / (float)ChunkSize);

    private static Color[] CreateChunk() {
        var chunk = new Color[ChunkSize * ChunkSize];
        Array.Fill(chunk, Color.Black);
        return chunk;
    }
}
