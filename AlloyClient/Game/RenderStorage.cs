using System.Collections.Generic;
using AlloyClient.AssetLibraries;
using AlloyClient.Assets;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.Game;

/// <summary>
/// The entities of a map. Static ones are kept by chunk: there are a lot of them and the server never drops them, so only the chunks
/// around the camera are updated and drawn. Everything that can move is in <see cref="Dynamic"/>
/// </summary>
public class RenderStorage {

    public readonly HashSet<Entity> Dynamic = [];
    public readonly HashSet<ConnectedObject> Connected = []; // from every chunk, they're all uploaded at once

    private readonly Dictionary<Vector2i, SceneryChunk> _chunks = [];
    private readonly List<Entity>[] _visible = new List<Entity>[(int)ModelType.Count];

    /// <summary> What has to be drawn, from the last <see cref="FindVisible"/>. Doesn't have the walls that are already on the GPU, or connected objects </summary>
    public List<Entity> this[ModelType modelType] => _visible[(int)modelType];

    public RenderStorage() {
        for (var i = 0; i < _visible.Length; i++) {
            _visible[i] = [];
        }
    }

    public bool TryGetChunk(Vector2i coords, out SceneryChunk chunk) => _chunks.TryGetValue(coords, out chunk);

    /// <param name="position"> The entity might not have one yet </param>
    public void Add(Entity entity, Vector2 position) {
        if (entity is ConnectedObject connected) {
            Connected.Add(connected);
        }

        if (!entity.IsScenery) {
            Dynamic.Add(entity);
            return;
        }

        var coords = new Vector2i((int)position.X / TileMap.ChunkSize, (int)position.Y / TileMap.ChunkSize);
        if (!_chunks.TryGetValue(coords, out var chunk)) {
            chunk = _chunks[coords] = new SceneryChunk(coords);
        }

        chunk.Add(entity);
    }

    public void Remove(Entity entity) {
        if (entity is ConnectedObject connected) {
            Connected.Remove(connected);
        }

        if (entity.Scenery == null) {
            Dynamic.Remove(entity);
        } else {
            RemoveFromChunk(entity);
        }
    }

    private void RemoveFromChunk(Entity entity) {
        var chunk = entity.Scenery;
        chunk.Remove(entity);
        if (chunk.Entities.Count == 0) {
            _chunks.Remove(chunk.Coords);
        }
    }

    /// <summary> For static entities that moved, they could be in any chunk from now on </summary>
    public void MakeDynamic(Entity entity) {
        if (entity.Scenery == null) {
            return;
        }

        RemoveFromChunk(entity);
        Dynamic.Add(entity);
    }

    public void Clear() {
        Dynamic.Clear();
        Connected.Clear();
        foreach (var chunk in _chunks.Values) {
            foreach (var entity in chunk.Entities) {
                entity.Scenery = null; // the camera could still be following one
            }
        }

        _chunks.Clear();
        foreach (var list in _visible) {
            list.Clear();
        }
    }

    /// <summary> See <see cref="Entity.Show"/> </summary>
    public void ShowAll(in Matrix4 matrix) {
        foreach (var entity in Dynamic) {
            entity.Show(matrix);
        }

        foreach (var chunk in _chunks.Values) {
            foreach (var entity in chunk.Entities) {
                entity.Show(matrix);
            }
        }
    }

    /// <param name="firstChunk"> The one at the top left </param>
    /// <param name="width"> In chunks </param>
    /// <param name="height"> Same </param>
    public void FindVisible(Vector2i firstChunk, int width, int height) {
        foreach (var list in _visible) {
            list.Clear();
        }

        AddVisible(Dynamic);
        for (var y = 0; y < height; y++) {
            for (var x = 0; x < width; x++) {
                if (_chunks.TryGetValue(firstChunk + new Vector2i(x, y), out var chunk)) {
                    AddVisible(chunk.Entities);
                }
            }
        }
    }

    private void AddVisible(HashSet<Entity> entities) {
        foreach (var entity in entities) {
            // Walls on the GPU only have to be here for their effects, those still change every frame
            if (!entity.Visible || entity is ConnectedObject || entity is Wall { IsOnGpu: true, Effect: null }) {
                continue;
            }

            _visible[(int)entity.ModelType].Add(entity);
        }
    }
}

/// <summary> The static entities in one chunk of the map. None of them have moved </summary>
public class SceneryChunk(Vector2i coords) {

    private static int _nextVersion; // unique across chunks, so a render slot can tell when its chunk changed

    public readonly Vector2i Coords = coords;
    public readonly HashSet<Entity> Entities = [];
    private readonly HashSet<Wall> _walls = []; // also in Entities

    public int WallVersion { get; private set; } = ++_nextVersion; // changes whenever the walls look different
    public bool HasWalls => _walls.Count > 0;

    public void Add(Entity entity) {
        entity.Scenery = this;
        Entities.Add(entity);
        if (entity is Wall wall) {
            _walls.Add(wall);
            SetWallsDirty();
        }
    }

    public void Remove(Entity entity) {
        entity.Scenery = null;
        Entities.Remove(entity);
        if (entity is Wall wall) {
            _walls.Remove(wall);
            SetWallsDirty();
        }
    }

    public void SetWallsDirty() => WallVersion = ++_nextVersion;

    public void BuildWalls(List<EntityVertexData> targets) {
        foreach (var wall in _walls) {
            if (wall.IsOnGpu) {
                wall.AddStaticFaces(targets);
            }
        }
    }
}
