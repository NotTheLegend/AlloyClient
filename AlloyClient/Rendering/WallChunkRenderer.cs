using System.Collections.Generic;
using Alloy.Engine.Graphics.Buffers;
using AlloyClient.Game;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.Rendering;

/// <summary> Same as <see cref="TileChunkRenderer"/> for the walls. Each chunk has its own buffer, most have few walls or none at all </summary>
public sealed class WallChunkRenderer {

    private static readonly List<EntityVertexData> Faces = []; // only needed until they're uploaded

    private readonly int _width; // in chunks
    private readonly int _height;
    private readonly Slot[] _slots;

    public WallChunkRenderer(int width, int height) {
        _width = width;
        _height = height;
        _slots = new Slot[width * height];
    }

    /// <summary> Has to be between <see cref="Render.StartDrawEntity"/> and the first flush </summary>
    /// <param name="firstChunk"> The one at the top left </param>
    public void Draw(RenderStorage storage, Vector2i firstChunk) {
        using var _ = AlloyTrace.Measure(ClientEvents.Walls);
        Render.StartDrawWalls();

        for (var i = 0; i < _slots.Length; i++) {
            var coords = firstChunk + new Vector2i(i % _width, i / _width);
            if (!storage.TryGetChunk(coords, out var chunk) || !chunk.HasWalls) {
                continue;
            }

            ref var slot = ref _slots[Mod(coords.X, _width) + Mod(coords.Y, _height) * _width];
            if (slot.Version != chunk.WallVersion) {
                Upload(ref slot, chunk);
            }

            if (slot.Count > 0) {
                Render.DrawWalls(slot.Buffer, slot.Count);
            }
        }

        Render.EndDrawWalls();
        return;

        static int Mod(int value, int size) => (value % size + size) % size;
    }

    private static void Upload(ref Slot slot, SceneryChunk chunk) {
        using var _ = AlloyTrace.Measure(ClientEvents.UploadWalls);
        Faces.Clear();
        chunk.BuildWalls(Faces);

        if (Faces.Count > (slot.Buffer?.Length ?? 0)) {
            slot.Buffer?.Delete();
            slot.Buffer = new StorageBuffer<EntityVertexData>(Faces.Count + Faces.Count / 2); // more walls show up while exploring
        }

        if (Faces.Count > 0) {
            slot.Buffer.SetData(Faces.AsReadOnlySpan());
        }

        slot.Count = Faces.Count;
        slot.Version = chunk.WallVersion;
    }

    public void Delete() {
        foreach (var slot in _slots) {
            slot.Buffer?.Delete();
        }
    }

    private struct Slot {
        public StorageBuffer<EntityVertexData> Buffer; // null until there's a wall
        public int Count;
        public int Version;
    }
}
