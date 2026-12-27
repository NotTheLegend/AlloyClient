using AlloyClient.Assets;
using AlloyClient.Assets.Libraries;
using AlloyClient.Assets.XmlStructs;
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
        set => SetMinimapColor(field = value);
    }

    private Color _color;

    private TileData _ground;
    private TileData[] _extras; // blends and edges, most tiles don't have any
    private int _extraCount;

    private void SetMinimapColor(Entity entity) {
        if (entity != null && entity.Properties.Static && entity.Properties.OccupySquare && !entity.Properties.NoMiniMap) {
            MinimapTexture.UncoverTile(X, Y, entity.GetDominateColor());
        } else {
            MinimapTexture.UncoverTile(X, Y, _color);
        }
    }

    /// <returns> How many were copied </returns>
    public int CopyTileData(Span<TileData> target) {
        target[0] = _ground;
        _extras.AsSpan(0, _extraCount).CopyTo(target[1..]);
        return _extraCount + 1;
    }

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

        if (GroundProperties.RandomOffset) {
            offx = (int)(Random.Shared.NextSingle() * texture.RawW()) / (float)texture.RawW();
            offy = (int)(Random.Shared.NextSingle() * texture.RawH()) / (float)texture.RawH();
        }

        var animate = new Vector4(0);
        var animateProp = GroundProperties.Animate;
        switch (animateProp.Type) {
            case GroundAnimate.State.Wave:
                animate.X = animateProp.DeltaX;
                animate.Y = animateProp.DeltaY;
                break;
            case GroundAnimate.State.Flow:
                animate.Z = animateProp.DeltaX;
                animate.W = animateProp.DeltaY;
                break;
        }
        
        // can be shrunk down to 48 bytes by making posOff vec4short & animate vec4h
        _ground = new TileData(new Vector4(X, Y, offx, offy), texture.ToVector4(), animate, new Vector4(-1)) { UVLayer = texture.Index };
        _extraCount = 0;
    }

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