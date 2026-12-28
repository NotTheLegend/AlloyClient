using System.Collections.Generic;
using System.Diagnostics;
using Alloy.Engine;
using Alloy.Engine.Graphics;
using AlloyClient.Assets;
using AlloyClient.Assets.Libraries;
using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game;
using AlloyClient.Game.Components;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Ui.MapEditor;
using AlloyClient.Ui.MapEditor.Tools;
using AlloyClient.Utils;

namespace AlloyClient.Rendering;

/// <summary>
/// Shows the map of the editor. Everything on it is drawn by <see cref="Map.Draw(in GameTime, in Camera, TileChunkRenderer, Vector2i, RenderStorage)"/>, like in the game.
/// This only decides which tiles and entities exist: the ones around the camera. When the tiles are too small to see what's on them there are none, just a color for each tile
/// </summary>
public sealed class EditorTileRenderer {

    private const float MinTileSize = 6; // in pixels, smaller ones are only a color

    // How many chunks fit on the GPU
    private const int SlotsX = 32;
    private const int SlotsY = 24; // more than the height of the screen, when it's turned it needs almost as many as the width

    private const int LoadMargin = 1; // in chunks, so there's already something when the camera moves
    private const int UnloadMargin = 2; // farther away, otherwise going back and forth would load the same ones over and over
    private const double LoadTime = 6; // ms per frame
    private const int MaxTileUpdates = 512; // per frame, with more of them it's faster to load their chunks again
    private const double ConnectedUpdateTime = 100; // ms between updates while loading, they all have to be uploaded at once
    private const double ConnectedPerMs = 100; // same, for how many there are

    private const int PageSize = 1024; // in tiles. They only take memory once there's something on them

    private const uint MapTextureUnit = 6; // the ones before it are set up in Main and Render.Screen
    private const uint RegionTextureUnit = 7;

    private const float LineWidth = 2;

    private static readonly Vector4 BackgroundColor = Color.RGB(0x2B2B2B).ToVector4();
    private static readonly Vector4 BackgroundLineColor = Color.RGB(0x343434).ToVector4();
    private static readonly Vector4 GridColor = new(1, 0, 0, 0x5F / 255f);
    private static readonly Vector4 BorderColor = new(1, 1, 1, 0x5F / 255f);
    private static readonly Vector4 SelectionColor = new(1, 1, 1, 1);
    private static readonly Vector4 HoverColor = new(1, 1, 1, 0.5f);
    private static readonly Vector4 EraserColor = new(1, 1, 1, 0x5F / 255f);
    private const float BrushAlpha = 0.9f;

    private static readonly HashSet<string> PlainClasses = ["Merchant", "GuildMerchant", "ClosedVaultChest"]; // the server tells them what to show

    private readonly Editor _editor;
    private readonly TileMap _tiles = new(false);
    private readonly TileChunkRenderer _chunks = new(SlotsX, SlotsY);
    private readonly RenderStorage _storage = new();

    private MapModel _map;
    private readonly Dictionary<Vector2i, Entity[]> _loaded = []; // the entities of each chunk, by tile
    private readonly HashSet<Vector2i> _outdated = []; // loaded, but too much of it changed
    private readonly List<Vector2i> _pending = []; // what has to be loaded, the last one is next
    private readonly List<Vector2i> _unloaded = []; // only needed for a moment
    private readonly HashSet<int> _changedTiles = []; // same

    // The chunks that should be loaded
    private Vector2i _firstChunk;
    private Vector2i _lastChunk;
    private bool _isPendingOutdated;

    private Matrix4 _matrix;
    private bool _hadQualityTiles;
    private bool _hadQualityObjects;
    private bool _haveConnectedChanged;
    private double _nextConnectedUpdate;

    // One pixel for each tile of the map
    private readonly Color[] _groundColors = new Color[ushort.MaxValue + 1];
    private readonly Color[] _objectColors = new Color[ushort.MaxValue + 1];
    private readonly Color[] _pageColors = new Color[PageSize * PageSize]; // only needed until they're uploaded
    private readonly List<MapPage> _pages = [];

    // For everything else that's drawn with the same shader, it always needs one
    private readonly Texture _emptyTexture = new(1, 1);
    private readonly Sampler _emptySampler;

    private readonly List<OverlayData> _overlays = [];
    private readonly List<Vector2i> _previewTiles = [];

    public int LoadedChunks => _loaded.Count;

    public EditorTileRenderer(Editor editor) {
        _editor = editor;
        _emptySampler = new Sampler(_emptyTexture, TextureFilter.Nearest, MapTextureUnit);
        MinimapTexture.ClearData();
        MinimapTexture.IsPaused = true; // otherwise it would remember every tile that has been on the screen
        foreach (var (type, data) in GroundLibrary.TypeToTextureData) {
            data.GetTexture(out _groundColors[type]);
        }

        foreach (var (type, data) in ObjectLibrary.TypeToTextureData) {
            var top = data.TopTexture?.DominantColor ?? Color.Transparent;
            _objectColors[type] = top.A > 0 ? top : data.DominantColor;
        }

        _groundColors[Const.DefaultTile] = Color.Transparent;
        Map.UseTiles(_tiles);
    }

    /// <summary> The game can use the map again after this </summary>
    public void Delete() {
        UnloadAll();
        DeletePages();
        _emptySampler.Delete();
        _emptyTexture.Delete();
        _chunks.Delete();
        Map.UseTiles(null);
        MinimapTexture.IsPaused = false;
    }

    #region Map

    /// <summary> Has to be called again when the size of it changes. Null for none </summary>
    public void SetMap(MapModel map) {
        _map = map;
        UnloadAll();
        DeletePages();
        _tiles.SetDimensions(map?.Width ?? 1, map?.Height ?? 1);
        if (map == null) {
            return;
        }

        for (var y = 0; y < map.Height; y += PageSize) {
            for (var x = 0; x < map.Width; x += PageSize) {
                _pages.Add(new MapPage(new TileRect(x, y, Math.Min(PageSize, map.Width - x), Math.Min(PageSize, map.Height - y))));
            }
        }

        UpdateColors(map.Bounds);
        map.ClearChanges();
    }

    private void DeletePages() {
        _pages.ForEach(page => page.Delete());
        _pages.Clear();
    }

    private void UnloadAll() {
        _loaded.Clear();
        _outdated.Clear();
        _pending.Clear();
        _storage.Clear();
        _tiles.Clear();
        _firstChunk = _lastChunk = new Vector2i(int.MinValue);
        Map.ConnectedObjectsChanged = true;
    }

    private Color GetMapColor(in MapTileData tile) {
        var color = _objectColors[tile.Object];
        return color.A > 0 && tile.Object != 0 ? color : _groundColors[tile.Ground];
    }

    private void UpdateColors(TileRect area) {
        foreach (var page in _pages) {
            var x = Math.Max(area.X, page.Area.X);
            var y = Math.Max(area.Y, page.Area.Y);
            var part = new TileRect(x, y, Math.Min(area.Right, page.Area.Right) - x, Math.Min(area.Bottom, page.Area.Bottom) - y);
            if (part.Width > 0 && part.Height > 0) {
                UpdateColors(page, part, false);
                UpdateColors(page, part, true);
            }
        }
    }

    private void UpdateColors(MapPage page, TileRect area, bool isRegions) {
        var isEmpty = true;
        var lastId = -1;
        var color = Color.Transparent;
        var i = 0;
        for (var y = area.Y; y < area.Bottom; y++) {
            for (var x = area.X; x < area.Right; x++) {
                var id = _map.Tiles.GetId(x, y);
                if (id != lastId) {
                    lastId = id;
                    var tile = _map.Tiles.Palette[id];
                    color = !isRegions ? GetMapColor(tile) : tile.Region == 0 ? Color.Transparent : ElementTextures.GetRegionColor(tile.Region);
                    isEmpty &= color.A == 0;
                }

                _pageColors[i++] = color;
            }
        }

        ref var layer = ref isRegions ? ref page.Regions : ref page.Map;
        if (layer == null) {
            if (isEmpty) {
                return;
            }

            layer = new MapLayer(page.Area, isRegions ? RegionTextureUnit : MapTextureUnit);
        }

        layer.Texture.SetData(_pageColors.AsSpan(0, i), new Vector4i(area.X - page.Area.X, area.Y - page.Area.Y, area.Width, area.Height));
    }

    /// <summary> Shows what was edited since the last frame </summary>
    private void ApplyChanges() {
        if (_map.ChangedArea is not { } area) {
            return;
        }

        UpdateColors(area);
        if (_map.HasTooManyChanges) {
            _outdated.UnionWith(_loaded.Keys);
            _isPendingOutdated = true;
            _map.ClearChanges();
            return;
        }

        _changedTiles.Clear();
        _changedTiles.UnionWith(_map.Changes);
        foreach (var index in _changedTiles) {
            var position = _map.GetPosition(index);
            var chunk = position / TileMap.ChunkSize;
            if (!_loaded.TryGetValue(chunk, out var entities) || _outdated.Contains(chunk)) {
                continue;
            }

            if (_changedTiles.Count <= MaxTileUpdates) {
                UpdateTile(position, entities);
            } else {
                _outdated.Add(chunk);
                _isPendingOutdated = true;
            }
        }

        _map.ClearChanges();
    }

    #endregion

    #region Chunks

    private static int GetIndexInChunk(Vector2i tile) => tile.Y % TileMap.ChunkSize * TileMap.ChunkSize + tile.X % TileMap.ChunkSize;

    private static ushort GetGround(in MapTileData data) {
        if (data.Ground == Const.DefaultTile && ObjectLibrary.TypeToObjectProps.TryGetValue(data.Object, out var props) && props.Class is "ConnectedWall" or "CaveWall") {
            return Const.CompositeTile; // the server does the same, they don't cover the whole tile
        }

        return GroundLibrary.TypeToGroundProps.ContainsKey(data.Ground) ? data.Ground : Const.DefaultTile;
    }

    /// <summary> The whole map would take too much memory, and most of it can't be seen anyway </summary>
    private void UpdateChunks(in EditorCamera camera) {
        var last = new Vector2i((_map.Width - 1) / TileMap.ChunkSize, (_map.Height - 1) / TileMap.ChunkSize);
        var firstChunk = Vector2i.Clamp(GetChunk(camera.Min) - new Vector2i(LoadMargin), Vector2i.Zero, last);
        var lastChunk = Vector2i.Clamp(GetChunk(camera.Max) + new Vector2i(LoadMargin), Vector2i.Zero, last);

        if (firstChunk != _firstChunk || lastChunk != _lastChunk) {
            _firstChunk = firstChunk;
            _lastChunk = lastChunk;
            _isPendingOutdated = true;
            UnloadFarChunks();
        }

        if (_isPendingOutdated) {
            _isPendingOutdated = false;
            FindPendingChunks(camera.Center);
        }

        var start = Stopwatch.GetTimestamp();
        while (_pending.Count > 0 && Stopwatch.GetElapsedTime(start).TotalMilliseconds < LoadTime) {
            LoadChunk(_pending[^1]);
            _pending.RemoveAt(_pending.Count - 1);
        }
    }

    private static Vector2i GetChunk(Vector2 position) => new((int)MathF.Floor(position.X / TileMap.ChunkSize), (int)MathF.Floor(position.Y / TileMap.ChunkSize));

    private void UnloadFarChunks() {
        _unloaded.Clear();
        foreach (var chunk in _loaded.Keys) {
            if (chunk.X < _firstChunk.X - UnloadMargin || chunk.X > _lastChunk.X + UnloadMargin || chunk.Y < _firstChunk.Y - UnloadMargin || chunk.Y > _lastChunk.Y + UnloadMargin) {
                _unloaded.Add(chunk);
            }
        }

        foreach (var chunk in _unloaded) {
            UnloadChunk(chunk);
        }
    }

    private void FindPendingChunks(Vector2 center) {
        _pending.Clear();
        for (var y = _firstChunk.Y; y <= _lastChunk.Y; y++) {
            for (var x = _firstChunk.X; x <= _lastChunk.X; x++) {
                var chunk = new Vector2i(x, y);
                if (!_loaded.ContainsKey(chunk) || _outdated.Contains(chunk)) {
                    _pending.Add(chunk);
                }
            }
        }

        _pending.Sort((a, b) => GetDistance(b).CompareTo(GetDistance(a)));
        return;

        float GetDistance(Vector2i chunk) => Vector2.DistanceSquared(((Vector2)chunk + new Vector2(0.5f)) * TileMap.ChunkSize, center);
    }

    private void UnloadChunk(Vector2i chunk) {
        if (!_loaded.Remove(chunk, out var entities)) {
            return;
        }

        foreach (var entity in entities) {
            if (entity != null) {
                _storage.Remove(entity);
                Map.ConnectedObjectsChanged |= entity is ConnectedObject;
            }
        }

        _outdated.Remove(chunk);
        _tiles.RemoveChunk(chunk);
    }

    private void LoadChunk(Vector2i chunk) {
        UnloadChunk(chunk);
        _tiles.AddChunk(chunk);

        var entities = _loaded[chunk] = new Entity[TileMap.ChunkArea];
        var start = chunk * TileMap.ChunkSize;
        var end = new Vector2i(Math.Min(start.X + TileMap.ChunkSize, _map.Width), Math.Min(start.Y + TileMap.ChunkSize, _map.Height));

        for (var y = start.Y; y < end.Y; y++) {
            for (var x = start.X; x < end.X; x++) {
                _tiles[new Vector2i(x, y)].SetType(GetGround(_map[new Vector2i(x, y)]));
            }
        }

        for (var y = start.Y; y < end.Y; y++) {
            for (var x = start.X; x < end.X; x++) {
                AddEntity(new Vector2i(x, y), entities);
            }
        }

        Map.OnChunkLoaded(chunk);
    }

    private void UpdateTile(Vector2i position, Entity[] entities) {
        ref var entity = ref entities[GetIndexInChunk(position)];
        if (entity != null) {
            _storage.Remove(entity);
            Map.ConnectedObjectsChanged |= entity is ConnectedObject;
            entity.OnRemovedFromMap();
            entity = null;
        }

        var ground = GetGround(_map[position]);
        if (_tiles[position].Type != ground) {
            Map.SetTileData(position.X, position.Y, ground);
        }

        AddEntity(position, entities);
    }

    #endregion

    #region Entities

    private void AddEntity(Vector2i position, Entity[] entities) {
        var data = _map[position];
        if (data.Object == 0 || !ObjectLibrary.TypeToObjectProps.TryGetValue(data.Object, out var props)) {
            return;
        }

        var id = _map.GetIndex(position);
        var entity = CreateEntity(props);
        entity.Init(id, props.ObjectType, props);
        if (entity.ModelType == ModelType.Null) { // it's missing
            entity = new Entity();
            entity.Init(id, props.ObjectType, props);
        }

        if (entity.GetType() == typeof(Entity)) {
            entity.CurrentTexture = ElementTextures.GetTexture(DrawType.Objects, data.Object);
            entity.SetTexture(entity.CurrentTexture, false);
        }

        var size = ObjectConfig.GetSize(data.Config);
        if (size > 0) {
            entity.Size = size;
        }

        if (ObjectConfig.GetName(data.Config) is { } name) {
            entity.SetName(name);
        }

        entity.SetPos(position.X + 0.5f, position.Y + 0.5f);
        entity.MoveTo(entity.X, entity.Y);
        entity.Show(_matrix);

        entities[GetIndexInChunk(position)] = entity;
        _storage.Add(entity);
        Map.ConnectedObjectsChanged |= entity is ConnectedObject;
    }

    private Entity CreateEntity(ObjectProperties props) {
        if (props.IsPlayer || PlainClasses.Contains(props.Class)) {
            return new Entity();
        }

        var entity = Entity.Create(props);
        return _editor.QualityObjects || entity is GroundObject or Sign ? entity : new Entity();
    }

    /// <summary> All of them are uploaded again whenever one changes, there can be too many to do it every frame </summary>
    private void LimitConnectedUpdates(double time) {
        _haveConnectedChanged |= Map.ConnectedObjectsChanged;
        Map.ConnectedObjectsChanged = _haveConnectedChanged && time >= _nextConnectedUpdate;
        if (Map.ConnectedObjectsChanged) {
            _haveConnectedChanged = false;
            _nextConnectedUpdate = time + Math.Max(_storage[ModelType.Connected].Count / ConnectedPerMs, _pending.Count > 0 ? ConnectedUpdateTime : 0);
        }
    }

    #endregion

    #region Drawing

    public void Draw(GameTime gameTime, in EditorCamera camera) {
        var gameCamera = camera.ToGameCamera();
        _overlays.Clear();
        _overlays.Add(new OverlayData(OverlayKind.Background, new Vector4(camera.Min.X - 1, camera.Min.Y - 1, camera.Max.X - camera.Min.X + 2, camera.Max.Y - camera.Min.Y + 2), BackgroundColor) { UV = BackgroundLineColor });
        if (_map == null) {
            DrawOverlays(gameCamera, camera, _emptySampler);
            return;
        }

        if (_hadQualityTiles != _editor.QualityTiles || _hadQualityObjects != _editor.QualityObjects) {
            _hadQualityTiles = _tiles.HasBlends = _editor.QualityTiles;
            _hadQualityObjects = _editor.QualityObjects;
            UnloadAll();
        }

        ApplyChanges();

        var visible = GetChunk(camera.Max) - GetChunk(camera.Min) + Vector2i.One;
        var isDetailed = camera.TileSize >= MinTileSize && visible.X + LoadMargin <= SlotsX && visible.Y + LoadMargin <= SlotsY;

        if (gameCamera.Matrix != _matrix) {
            _matrix = gameCamera.Matrix;
            if (isDetailed) {
                foreach (var entities in _storage.Types) {
                    foreach (var entity in entities) {
                        entity.Show(_matrix);
                    }
                }
            }
        }

        if (isDetailed) {
            UpdateChunks(camera);
        } else if (_loaded.Count > 0) {
            UnloadAll();
        }

        DrawOverlays(gameCamera, camera, _emptySampler);
        if (!isDetailed || _pending.Count > 0) { // also under the chunks that aren't there yet
            DrawPages(gameCamera, camera, false);
        }

        if (isDetailed) {
            LimitConnectedUpdates(gameTime.TotalMs);
            Render.SetShaderParams(gameTime, gameCamera, camera.GameZoom);
            Map.Draw(gameTime, gameCamera, _chunks, GetChunk(camera.Min) - new Vector2i(LoadMargin), _storage);
        }

        DrawPages(gameCamera, camera, true);

        _overlays.Clear();
        var bounds = new Vector4(0, 0, _map.Width, _map.Height);
        if (_editor.ShowGrid) {
            _overlays.Add(new OverlayData(OverlayKind.Grid, bounds, GridColor));
        }

        _overlays.Add(OverlayData.CreateOutline(bounds, BorderColor, LineWidth));
        if (_map.Selection is { } selection) {
            _overlays.Add(OverlayData.CreateOutline(new Vector4(selection.X, selection.Y, selection.Width, selection.Height), SelectionColor, LineWidth));
        }

        if (_editor.HoveredTile is { } tile) {
            AddPreview(tile);
        }

        DrawOverlays(gameCamera, camera, _emptySampler);
    }

    private void DrawPages(in Camera gameCamera, in EditorCamera camera, bool drawRegions) {
        foreach (var page in _pages) {
            var area = page.Area;
            var layer = drawRegions ? page.Regions : page.Map;
            if (layer == null || area.X > camera.Max.X || area.Right < camera.Min.X || area.Y > camera.Max.Y || area.Bottom < camera.Min.Y) {
                continue;
            }

            layer.Sampler.Bind(drawRegions ? RegionTextureUnit : MapTextureUnit); // all of the pages use the same ones
            _overlays.Clear();
            _overlays.Add(new OverlayData(OverlayKind.Map, new Vector4(area.X, area.Y, area.Width, area.Height), Vector4.One));
            DrawOverlays(gameCamera, camera, layer.Sampler);
        }
    }

    private void DrawOverlays(in Camera gameCamera, in EditorCamera camera, Sampler mapTexture) => Render.DrawOverlays(_overlays.AsReadOnlySpan(), gameCamera, camera.TileSize, mapTexture);

    private void AddPreview(Vector2i tile) {
        var tool = _editor.Tool;
        var brush = _editor.Brush;
        if (tool.Preview == ToolPreview.Outline || tool.Preview == ToolPreview.Brush && !brush.HasElement) {
            _overlays.Add(OverlayData.CreateOutline(new Vector4(tile.X, tile.Y, 1, 1), HoverColor, LineWidth));
            return;
        }

        _previewTiles.Clear();
        tool.AddPreviewTiles(tile, _previewTiles);

        var texture = tool.Preview == ToolPreview.Brush ? ElementTextures.GetTexture(brush.DrawType, brush.Element) : new AtlasData();
        if (texture.HasArea) {
            texture.RemovePadding();
        }

        var color = tool.Preview == ToolPreview.Brush && brush.DrawType == DrawType.Regions ? ElementTextures.GetRegionColor(brush.Element).ToVector4() : EraserColor;
        foreach (var position in _previewTiles) {
            if (_map.CanEdit(position)) {
                var rect = new Vector4(position.X, position.Y, 1, 1);
                _overlays.Add(texture.HasArea ? OverlayData.CreateSprite(rect, texture, BrushAlpha) : new OverlayData(OverlayKind.Color, rect, color));
            }
        }
    }

    #endregion

    /// <summary> The colors of a part of the map. Null while there aren't any </summary>
    private sealed class MapPage(TileRect area) {

        public readonly TileRect Area = area;
        public MapLayer Map;
        public MapLayer Regions;

        public void Delete() {
            Map?.Delete();
            Regions?.Delete();
        }
    }

    private sealed class MapLayer {

        public readonly Texture Texture;
        public readonly Sampler Sampler;

        public MapLayer(TileRect area, uint textureUnit) {
            Texture = new Texture(area.Width, area.Height);
            Texture.Clear(Color.Transparent);
            Sampler = new Sampler(Texture, TextureFilter.Nearest, textureUnit);
        }

        public void Delete() {
            Sampler.Delete();
            Texture.Delete();
        }
    }
}
