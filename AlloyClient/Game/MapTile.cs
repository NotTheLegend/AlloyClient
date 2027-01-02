using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Assets;
using AlloyClient.Game.Components;
using AlloyClient.Game.Objects;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game;

public class MapTile(Vector2i position) {

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(MapTile));

    private const int MaxExtras = 8;
    public const int MaxTileData = MaxExtras + 1;

    private static readonly TileData[] BuildBuffer = new TileData[MaxExtras];

    public readonly int X = position.X;
    public readonly int Y = position.Y;

    public ushort Type = Const.DefaultTile;
    public GroundProperties GroundProperties = GroundLibrary.TypeToGroundProps[Const.DefaultTile];
    public TextureData TextureData = GroundLibrary.TypeToTextureData[Const.DefaultTile];
    
    public int Sink => GroundProperties.Sink ? (_extraCount > 0 ? 6 : 12) : 0;

    public Entity OccupiedObject { 
        get;
        set {
            var wasWall = IsWall(field);
            SetMinimapColor(field = value);
            if (IsWall(value) != wasWall) {
                Map.OnWallChanged(X, Y, !wasWall);
            }
        }
    }

    private Color _color;

    private TileData _ground;
    private TileData[] _extras; // blends and edges, most tiles don't have any
    private int _extraCount;
    private TileData[] _top; // what's above the players, only a few tiles have it
    private int _walls; // one bit for each of the 9 tiles around it, including itself

    public bool HasTop => _top != null;

    public bool HasFullWall => OccupiedObject is Wall or ConnectedObject { IsFullWall: true };

    /// <summary> Doesn't have a ground of its own, each corner continues the one next to it. Cave walls don't cover their whole tile, they always need this </summary>
    public bool IsComposite => Type == Const.CompositeTile || OccupiedObject is CaveWall;

    private static bool IsWall(Entity entity) => entity is Wall || entity is ConnectedObject && entity.Properties.FullOccupy;

    /// <param name="x"> From this tile, -1 to 1 </param>
    /// <param name="y"> Same </param>
    public void SetWall(int x, int y, bool isWall) {
        var bit = 1 << (y + 1) * 3 + x + 1;
        _walls = isWall ? _walls | bit : _walls & ~bit;
    }

    /// <param name="tiles"> The 9 around it, same as in <see cref="Rebuild"/> </param>
    public void FindWalls(ReadOnlySpan<MapTile> tiles) {
        _walls = 0;
        for (var i = 0; i < tiles.Length; i++) {
            if (IsWall(tiles[i]?.OccupiedObject)) {
                _walls |= 1 << i;
            }
        }
    }

    private void SetMinimapColor(Entity entity) {
        if (entity != null && entity.Properties.Static && entity.Properties.OccupySquare && !entity.Properties.NoMiniMap) {
            MinimapTexture.UncoverTile(X, Y, entity.GetDominateColor());
        } else {
            MinimapTexture.UncoverTile(X, Y, _color);
        }
    }

    /// <returns> How many were copied </returns>
    public int CopyTileData(Span<TileData> target) {
        var count = 0;
        if (!IsComposite) {
            target[count++] = _ground;
        }

        _extras.AsSpan(0, _extraCount).CopyTo(target[count..]);
        count += _extraCount;
        for (var i = 0; i < count; i++) {
            target[i].Walls = _walls;
        }

        return count;
    }

    public TileData GetTop() => _top[0];

    public void SetType(ushort type) {
        Type = type;
        var known = type;
        if (!GroundLibrary.TypeToGroundProps.ContainsKey(type)) {
            Logger.Log(LogLevel.Warning, $"Unknown ground type: 0x{type:x4}");
            known = Const.DefaultTile; // looks and acts like nothing is there
        }

        GroundProperties = GroundLibrary.TypeToGroundProps[known];
        TextureData = GroundLibrary.TypeToTextureData[known];

        var texture = TextureData.GetTexture(out _color, true);
        texture.RemovePadding();
        
        SetMinimapColor(OccupiedObject);

        var offx = GroundProperties.XOffset;
        var offy = GroundProperties.YOffset;

        if (GroundProperties.RandomOffset && GroundProperties.Animate.Type == GroundAnimate.State.None) { // animated ones have to line up with each other
            offx = (int)(Random.Shared.NextSingle() * texture.RawW()) / (float)texture.RawW();
            offy = (int)(Random.Shared.NextSingle() * texture.RawH()) / (float)texture.RawH();
        }

        // can be shrunk down to 48 bytes by making posOff vec4short & animate vec4h
        _ground = new TileData(new Vector4(X, Y, offx, offy), texture.ToVector4(), GetAnimate(GroundProperties.Animate), new Vector4(-1)) { UVLayer = texture.Index };
        _extraCount = 0;
        _top = TextureData.TopTexture == null ? null : [CreateTop(TextureData.TopTexture.GetTexture(true))];
    }

    private TileData CreateTop(AtlasData texture) {
        texture.RemovePadding();
        return new TileData(new Vector4(X, Y, 0, 0), texture.ToVector4(), GetAnimate(GroundProperties.TopAnimate), new Vector4(-1)) { UVLayer = texture.Index };
    }

    private static Vector4 GetAnimate(GroundAnimate animate) => animate.Type switch {
        GroundAnimate.State.Wave => new Vector4(animate.DeltaX, animate.DeltaY, 0, 0),
        GroundAnimate.State.Flow => new Vector4(0, 0, animate.DeltaX, animate.DeltaY),
        _ => Vector4.Zero
    };

    public void Rebuild(Span<MapTile> tiles) {
        _extraCount = TileBuilder.Build(this, BuildBuffer, tiles);
        if (_extraCount > (_extras?.Length ?? 0)) {
            _extras = new TileData[_extraCount];
        }

        BuildBuffer.AsSpan(0, _extraCount).CopyTo(_extras);
    }

    public TileData CloneWithBlend(int x, int y, AtlasData mask) {
        var tile = _ground;
        tile.Position.X = x;
        tile.Position.Y = y;
        tile.Mask = mask.ToVector4();
        tile.MaskLayer = mask.Index;
        return tile;
    }
    
    public TileData CloneWithEdge(AtlasData uv, bool swizzle = false) {
        var tile = _ground;
        tile.Position.Z = tile.Position.W = 0; // only the ground itself is offset and animated, edges have to stay at the border
        tile.Animate = Vector4.Zero;
        tile.UV = uv.ToVector4();
        tile.UVLayer = uv.Index;
        tile.Swizzle = swizzle ? 1 : 0;
        return tile;
    }

    public bool IsWalkable() {
        return !GroundProperties.NoWalk && (OccupiedObject == null || !OccupiedObject.Properties.OccupySquare);
    }
}