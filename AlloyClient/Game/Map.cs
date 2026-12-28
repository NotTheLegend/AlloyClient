using System.Collections.Generic;
using System.Diagnostics;
using AlloyClient.Assets;
using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Objects;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.ParticleEffects;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;
using Alloy.Engine;
using AlloyClient.Logging;
using AlloyClient.Utils;
using Microsoft.Extensions.Logging;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Game;

public class TileMap {
    
    public const int ChunkSize = 16;
    public const int ChunkArea = ChunkSize * ChunkSize;
    public const int ChunkDataSize = ChunkArea *  MapTile.MaxTileData;
    public const int ChunkRenderSize = ChunkArea * 5;
    
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(TileMap));

    private static int _nextVersion; // unique across chunks, so a render slot can tell when its chunk changed

    private int _width;
    private int _height;
    
    private readonly Dictionary<Vector2i, TileChunk> _chunks = [];

    public MapTile this[Vector2i coords] => Get(coords);

    public void SetDimensions(int width, int height) {
        _width = width;
        _height = height;
    }

    public void SetTileChange(Vector2i coords) {
        var chunkId = new Vector2i(coords.X / ChunkSize, coords.Y / ChunkSize);
        
        if (!_chunks.TryGetValue(chunkId, out var chunk)) {
            return;
        }
        
        chunk.SetDirty();
    }

    public bool TryGetChunk(Vector2i chunkCoords, out TileChunk chunk) => _chunks.TryGetValue(chunkCoords, out chunk);
    
    public void Clear() => _chunks.Clear();
    
    private MapTile Get(Vector2i coords) {
        if (coords.X < 0 || coords.X >= _width || coords.Y < 0 || coords.Y >= _height) {
            return null;
        }
        
        var chunkId = new Vector2i(coords.X / ChunkSize, coords.Y / ChunkSize);

        if (!_chunks.TryGetValue(chunkId, out var chunk)) {
            chunk = _chunks[chunkId] = new TileChunk();
        }

        return chunk.Get(coords);
    }
    
    public class TileChunk {
        
        // Shared, it's only needed until the data is uploaded. One for each chunk takes a lot of memory
        private static readonly TileData[] Buffer = new TileData[ChunkDataSize];
        private static readonly TileData[] TopBuffer = new TileData[ChunkArea];
        
        private readonly MapTile[] _tiles = new MapTile[ChunkArea];

        public int Version { get; private set; } = ++_nextVersion; // changes whenever the tiles do

        public int RenderCount { get; private set; } // from the last BuildData
        public int TopCount { get; private set; } // same

        /// <summary> What goes over the entities. Only valid after BuildData, until the next chunk is built </summary>
        public ReadOnlySpan<TileData> Tops => TopBuffer.AsSpan(0, TopCount);

        public MapTile Get(Vector2i coords) {
            var index = (coords.Y % ChunkSize) * ChunkSize + (coords.X % ChunkSize);
            return _tiles[index] ?? (_tiles[index] = new MapTile(coords));
        }

        public void SetDirty() => Version = ++_nextVersion;

        /// <summary> Only valid until the next chunk is built </summary>
        public ReadOnlySpan<TileData> BuildData() {
            var count = 0;
            TopCount = 0;
            foreach (var tile in _tiles) {
                if (tile is null || tile.Type == Const.DefaultTile) {
                    continue;
                }

                count += tile.CopyTileData(Buffer.AsSpan(count));
                if (tile.HasTop) {
                    TopBuffer[TopCount++] = tile.GetTop();
                }
            }

            // this should never trigger
            if (count > ChunkRenderSize) {
                Logger.Error($"Chunk data exceeds expected maximum length {count}/{ChunkRenderSize}");
                count = ChunkRenderSize;
            }

            RenderCount = count;
            return Buffer.AsSpan(0, count);
        }
    }
}

public static class Map {
    
    public const int ViewRadiusX = 3;
    public const int ViewRadiusY = 2;
    public const int ViewDiameterX = ViewRadiusX * 2 + 1;
    public const int ViewDiameterY = ViewRadiusY * 2 + 1;
    public const int VisibleChunks = ViewDiameterX * ViewDiameterY;

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(Map));
    
    public const int TileRenderDistance = 20;

    public static GameTime LastGameTime;

    public static double CurrentTime;

    public static int Width;
    public static int Height;
    public static string Name;
    public static string DisplayName;
    public static int Difficulty;
    public static uint Seed;
    public static ClientRandom DamageRandom; // only for shots that are sent to the server, once for each
    public static int Background;
    public static bool AllowPlayerTeleport;
    public static bool ShowDisplays;
    
    private static readonly TileMap Tiles = new ();
    public static readonly RenderStorage EntityStorage = new();
    public static readonly Dictionary<int, Player> Players = new();
    public static readonly Dictionary<int, Entity> Entities = new(); // todo: add players to separate dic for minimap prio
    public static readonly Dictionary<int, Entity> InteractiveObjects = new();
    
    public static readonly List<ParticleEffect> ParticleGenerators = [];

    public static int ParticleGenCount;

    private static readonly List<Projectile> Projectiles = [];

    public static int LocalPlayerId;
    public static Player LocalPlayer;

    private static int _particleCount;
    private static readonly ParticleData[] Particles = new ParticleData[30000];

    private static readonly List<EntityVertexData> RenderTargets = [];

    public static bool ConnectedObjectsChanged;
    private static readonly List<VertexConnected> ConnectedVertices = [];

    private static readonly HashSet<Vector2i> SightCircle = [];

    static Map() {
        for (var x = -TileRenderDistance; x < TileRenderDistance; x++) {
            for (var y = -TileRenderDistance; y < TileRenderDistance; y++) {
                if (x * x + y * y >= TileRenderDistance * TileRenderDistance) {
                    continue;
                }

                SightCircle.Add(new Vector2i(x, y));
            }
        }
    }

    public static void InitMap(int width, int height, string name, string display, int diff, uint seed, int background, bool allowTp, bool showDisplays) {
        Width = width;
        Height = height;
        Name = name;
        DisplayName = display;
        Difficulty = diff;
        Seed = seed;
        DamageRandom = new ClientRandom(seed);
        Background = background;
        AllowPlayerTeleport = allowTp;
        ShowDisplays = showDisplays;
        
        Minimap.OnNewMap.Dispatch(width, height);
        Tiles.SetDimensions(width, height);
    }

    public static void Update(in GameTime gameTime, in Camera camera) {
        CurrentTime = gameTime.TotalMs;
        var time = gameTime.TotalMs;
        var dt = gameTime.ElapsedMs;

        _cameraChunk = GetChunk(camera.Position);

        foreach (var (objectId, entity) in Entities) {
            if (entity != LocalPlayer && !entity.Update(time, dt)) {
                RemoveEntity(objectId);
                //Entities.Remove(objectId);
            }

            entity.UpdateVisibility(in camera.Matrix);
        }

        for (var i = ParticleGenCount - 1; i >= 0; i--) {
            var gen = ParticleGenerators[i];
            if (gen.Update(time, dt)) {
                continue;
            }

            ParticleGenCount--;
            ParticleGenerators[i] = ParticleGenerators[ParticleGenCount];
            ParticleGenerators[ParticleGenCount] = null;
        }

        for (var i = Projectiles.Count - 1; i >= 0; i--) {
            var proj = Projectiles[i];
            if (proj.Update(gameTime))
                continue;
            
            ObjectPools.Projectiles.Push(proj);

            var idx = Projectiles.Count - 1;
            Projectiles[i] = Projectiles[idx];
            Projectiles.RemoveAt(idx);
        }
    }

    public static void AdvanceProjectiles(TimedPosition from, TimedPosition to) {
        foreach (var projectile in Projectiles) {
            projectile.Advance(from, to);
        }
    }

    public static void OnPlayerTeleport(Vector2 position) {
        foreach (var projectile in Projectiles) {
            projectile.OnPlayerTeleport(position);
        }
    }

    public static void FixedUpdate(in GameTime gameTime) {
        foreach (var projectile in Projectiles) {
            projectile.FixedUpdate(in gameTime);
        }
    }
    
    private static readonly int[] SlotVersions = new int[VisibleChunks];
    private static readonly int[] DrawFirst = new int[VisibleChunks];
    private static readonly int[] DrawCount = new int[VisibleChunks];
    private static readonly int[] TopFirst = new int[VisibleChunks];
    private static readonly int[] TopCount = new int[VisibleChunks];

    private static Vector2i _cameraChunk;

    private static Vector2i GetChunk(Vector2 position) => new ((int)position.X / TileMap.ChunkSize, (int)position.Y / TileMap.ChunkSize);
    
    public static bool IsChunkVisible(Vector2 position) {
        var offset = GetChunk(position) - _cameraChunk;
        return Math.Abs(offset.X) <= ViewRadiusX && Math.Abs(offset.Y) <= ViewRadiusY;
    }

    private static int ChunkToSlot(Vector2i coords) {
        return ChunkMod(coords.X, ViewDiameterX) + ChunkMod(coords.Y, ViewDiameterY) * ViewDiameterX;
        static int ChunkMod(int value, int size) => (value % size + size) % size;
    }

    public static void Draw(in GameTime gameTime, in Camera camera) {
        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.CullFace);

        LastGameTime = gameTime;

        #region Tile
        
        var firstChunk = _cameraChunk - new Vector2i(ViewRadiusX, ViewRadiusY);
        var draws = 0;
        var topDraws = 0;
        var tileCount = 0;

        for (var i = 0; i < VisibleChunks; i++) {
            var coords = firstChunk + new Vector2i(i % ViewDiameterX, i / ViewDiameterX);
            if (!Tiles.TryGetChunk(coords, out var chunk)) {
                continue;
            }

            var slot = ChunkToSlot(coords);
            if (SlotVersions[slot] != chunk.Version) {
                var data = chunk.BuildData();
                if (data.Length > 0) {
                    Render.UploadTileChunk(slot, data);
                }

                if (chunk.TopCount > 0) {
                    Render.UploadTopChunk(slot, chunk.Tops);
                }

                SlotVersions[slot] = chunk.Version;
            }

            if (chunk.RenderCount == 0) {
                continue;
            }

            DrawFirst[draws] = slot * TileMap.ChunkRenderSize * 6;
            DrawCount[draws] = chunk.RenderCount * 6;
            draws++;
            tileCount += chunk.RenderCount;

            if (chunk.TopCount > 0) {
                TopFirst[topDraws] = Render.GetTopStart(slot) * 6;
                TopCount[topDraws] = chunk.TopCount * 6;
                topDraws++;
            }
        }

        Render.DrawTileChunks(DrawFirst.AsSpan(0, draws), DrawCount.AsSpan(0, draws), tileCount);
        
        #endregion

        #region Ground objects

        // Part of the floor: over the tiles, under everything else. There's no depth test yet, so they never cover anything
        RenderTargets.Clear();
        foreach (var entity in EntityStorage[ModelType.PbTile]) {
            if (entity.Visible) {
                entity.Draw(RenderTargets, gameTime.TotalMs);
            }
        }

        Render.StartDrawEntity();
        Render.FlushBufferEntity(RenderTargets);

        #endregion

        #region Shadows

        Render.StartDrawShadow();

        foreach (var entity in EntityStorage[ModelType.PbObject]) {
            if (entity.Visible) {
                entity.DrawShadow();
            }
        }

        foreach (var projectile in Projectiles) {
            Render.DrawShadow(projectile.DrawShadow());
        }

        Render.EndShadowDraw();

        #endregion

        GL.Enable(EnableCap.DepthTest);

        #region Particles

        Render.DrawParticles(Particles, _particleCount);
        _particleCount = 0;

        #endregion
        
        GL.Enable(EnableCap.CullFace);

        #region Entities
        
        RenderTargets.Clear();
        
        Render.StartDrawModel();

        for (var i = 0; i < EntityStorage.Types.Length; i++) {
            var type = (ModelType)i;
            var list = EntityStorage.Types[i];
            if (type is ModelType.Null or ModelType.PbObject or ModelType.PbTile or ModelType.Connected) continue;

            Render.SetEntityModel(type);

            foreach (var entity in list) {
                if (entity.Visible) {
                    entity.Draw(RenderTargets, gameTime.TotalMs);
                    Render.LastDrawCountEntities++;
                }

            }

            Render.FlushBufferModel();
        }

        if (ConnectedObjectsChanged) {
            UpdateConnectedObjects();
        }

        Render.DrawConnected();
        
        GL.Disable(EnableCap.CullFace);
        
        Render.StartDrawEntity();
        
        foreach (var entity in EntityStorage[ModelType.PbObject]) {
            if (entity.Visible) {
                entity.Draw(RenderTargets, gameTime.TotalMs);
            }
        }

        foreach (var projectile in Projectiles) {
            RenderTargets.Add(projectile.Draw(in camera.DepthMatrix));
        }

        Render.FlushBufferEntity(RenderTargets);
        Render.LastDrawCountEntities += RenderTargets.Count;

        #endregion

        // Like ceilings, players can't see themselves under one
        GL.Disable(EnableCap.DepthTest);
        Render.DrawTopChunks(TopFirst.AsSpan(0, topDraws), TopCount.AsSpan(0, topDraws));
    }

    private static void UpdateConnectedObjects() {
        ConnectedObjectsChanged = false;
        ConnectedVertices.Clear();

        foreach (var entity in EntityStorage[ModelType.Connected]) {
            ((ConnectedObject)entity).AddVertices(ConnectedVertices);
        }

        Render.SetConnectedData(ConnectedVertices);
    }

    public static MapTile LookupTile(Vector2 position) => LookupTile((int)position.X, (int)position.Y);

    public static bool LookupTile(int x, int y, out MapTile tile) => (tile = LookupTile(x, y)) != null;
    
    public static MapTile LookupTile(int x, int y) => LookupTile(new Vector2i(x, y));
    
    public static bool LookupTile(Vector2i position, out MapTile tile) => (tile = LookupTile(position)) != null;
    
    public static MapTile LookupTile(Vector2i position) => Tiles[position];

    private static readonly MapTile[] RebuildData = new MapTile[9];

    public static void SetTileData(int x, int y, ushort type) {
        if (!LookupTile(x, y, out var tile)) {
            return;
        }

        tile.SetType(type);
        
        for (var y1 = y - 1; y1 <= y + 1; y1++){
            for (var x1 = x - 1; x1 <= x + 1; x1++) {
                RebuildTile(LookupTile(x1, y1));
            }
        }
        
        Array.Clear(RebuildData);
    }

    private static void RebuildTile(MapTile tile) {
        if (tile is null) {
            return;
        }
        
        var idx = 0;
        for (var y1 = tile.Y - 1; y1 <= tile.Y + 1; y1++){
            for (var x1 = tile.X - 1; x1 <= tile.X + 1; x1++) {
                RebuildData[idx++] = LookupTile(x1, y1);
            }
        }
        
        tile.Rebuild(RebuildData);
        ConnectedObjectsChanged |= tile.OccupiedObject is ConnectedObject; // sides next to unknown tiles are black
        Tiles.SetTileChange(new Vector2i(tile.X, tile.Y));
    }

    /// <summary> The tiles around walls are darker, and composite ones don't continue the ground under them </summary>
    public static void OnWallChanged(int x, int y, bool isWall) {
        for (var offsetY = -1; offsetY <= 1; offsetY++) {
            for (var offsetX = -1; offsetX <= 1; offsetX++) {
                if (LookupTile(x + offsetX, y + offsetY, out var tile)) {
                    tile.SetWall(-offsetX, -offsetY, isWall);
                    ConnectedObjectsChanged |= tile.OccupiedObject is ConnectedObject; // and sides next to walls
                    Tiles.SetTileChange(new Vector2i(tile.X, tile.Y));

                    if (tile.IsComposite || offsetX == 0 && offsetY == 0) { // its own tile could have stopped being one
                        RebuildTile(tile);
                    }
                }
            }
        }

        Array.Clear(RebuildData);
    }

    public static void AddParticleEffect(ParticleEffect effect) {
        if (ParticleGenCount == ParticleGenerators.Count) {
            ParticleGenerators.Add(effect);
        } else {
            ParticleGenerators[ParticleGenCount] = effect;
        }
        
        ParticleGenCount++;
    }

    public static void AddEntity(Entity en, Position position) {
        if (!Entities.TryAdd(en.ObjectId, en))
            return;

        EntityStorage.Add(en);
        ConnectedObjectsChanged |= en is ConnectedObject;

        if (en is Player p) {
            Players.TryAdd(p.ObjectId, p);
        }
            

        if (InteractPanel.IsInteractiveObject(en))
            InteractiveObjects.TryAdd(en.ObjectId, en);

        en.OnAddedToMap(position);
    }

    public static void RemoveEntity(int id) {
        if (!Entities.Remove(id, out var en)) 
            return;

        Players.Remove(id);
        InteractiveObjects.Remove(id);

        EntityStorage.Remove(en);
        ConnectedObjectsChanged |= en is ConnectedObject;
        en.OnRemovedFromMap();
    }

    public static void AddProjectile(Projectile proj) {
        Projectiles.Add(proj);
    }

    public static void AddParticles(ParticleData[] particles, int count) {
        if (_particleCount + count > Particles.Length)
            count = Particles.Length - _particleCount;

        if (count < 1) return;
        
        Array.Copy(particles, 0, Particles, _particleCount, count);
        _particleCount += count;
    }

    public static void AddParticle(ParticleData particle) {
        if (_particleCount + 1 > Particles.Length) return;

        Particles[_particleCount] = particle;
        _particleCount++;
    }

    public static void Reset() { 
        PlayerTimeline.Reset();

        Height = 0;
        Name = null;
        DisplayName = null;
        Difficulty = 0;
        Seed = 0;
        Background = 0;
        AllowPlayerTeleport = false;
        ShowDisplays = false;

        PartyData.Clear();
        Camera.StopShake();
        
        Entities.Clear();
        Players.Clear();
        InteractiveObjects.Clear();
        EntityStorage.Clear();
        ConnectedObjectsChanged = true;
        
        Projectiles.Clear();
        ParticleGenerators.Clear();
        ParticleGenCount = 0;

        LocalPlayerId = 0;
        LocalPlayer = null;

        Tiles.Clear();
    }

    public static void OnLocalPlayerCreated(Entity entity) {
        if (LocalPlayer != null) {
            Logger.Log(LogLevel.Error, "Local player already exists");
            return;
        }

        if (entity is not Player player) {
            Logger.Log(LogLevel.Error, "Local player is not a player");
            return;
        }

        LocalPlayer = player;
        MinimapLayer.SetFocus(player);
        GameScreen.GameSprite.CreatePlayerDependentAssets();
    }
}

public class RenderStorage {
    public readonly HashSet<Entity>[] Types = new HashSet<Entity>[(int)ModelType.Count];

    public HashSet<Entity> this[ModelType modelType] => Types[(int)modelType];
    
    public RenderStorage() {
        for (var i = 0; i < Types.Length; i++)
            Types[i] = new HashSet<Entity>();
    }

    public void Clear() {
        for (var i = 0; i < Types.Length; i++)
            Types[i].Clear();
    }
    
    public void Add(Entity entity) => Types[(int)entity.ModelType].Add(entity);

    public void Remove(Entity entity) => Types[(int)entity.ModelType].Remove(entity);
}