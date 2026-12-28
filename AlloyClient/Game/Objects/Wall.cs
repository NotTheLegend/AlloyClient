using System.Collections.Generic;
using AlloyClient.Assets;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public sealed class Wall(int height) : Entity {

    private const int FaceFront = 0;
    private const int FaceRight = 3;
    private const int FaceTop = 4;

    // The tile each side touches, in the order of the faces: front, back, left, right
    private static readonly Vector2i[] FaceSides = [new(0, 1), new(0, -1), new(-1, 0), new(1, 0)];

    private readonly int _height = height; // in tiles

    private AtlasData _topTexture;

    private readonly MapTile[] _neighbors = new MapTile[FaceSides.Length]; // same order, null outside the map
    private Vector2i? _neighborsOf; // the tile they were looked up from

    // Spawned ones can be anywhere on their tile, walls always fill the whole tile
    private Vector2 TileCorner => new((int)X, (int)Y);
    
    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        RenderState.SetTexture(texture);
    }
    
    public override Color GetDominateColor() => TextureData.TopTexture.DominantColor;
    
    protected override void InitRenderState() {
        RenderInfo = new EntityVertexInfo(EntityVertexType.Wall, true);
        HeightOffset = -_height; // text shows up on top
        
        SetTexture(CurrentTexture, false);

        _topTexture = TextureData.GetTopTexture();
        _topTexture.RemovePadding();
    }

    public override void UpdateDepth(in Matrix4 matrix) {
        Vector3.TransformPerspective(new Vector3(TileCorner + new Vector2(0.5f), 0), matrix, out var pos);
        RenderInfo.SortId = 0.5f + 0.4f * pos.Y + DepthOffset;
    }

    private void FindNeighbors() {
        var tile = new Vector2i((int)X, (int)Y);
        if (_neighborsOf == tile) {
            return;
        }

        _neighborsOf = tile;
        for (var face = 0; face < FaceSides.Length; face++) {
            _neighbors[face] = Map.LookupTile(tile + FaceSides[face]);
        }
    }

    /// <summary> Sides against another wall or a tile we haven't seen are plain black, there's nothing to see them from </summary>
    private static bool IsBlackedOut(MapTile neighbor, int level) {
        if (neighbor == null || neighbor.Type == Const.DefaultTile) {
            return true;
        }

        return neighbor.OccupiedObject is Wall wall && level < wall._height; // higher walls still show above lower ones
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        var corner = new Vector3(TileCorner, Z); // the shader builds the faces from the tile's corner

        RenderState.SetInfo(RenderInfo);
        FindNeighbors();
        
        for (var level = 0; level < _height; level++) {
            RenderState.SetPosition(corner + new Vector3(0, 0, level));
            for (var face = FaceFront; face <= FaceRight; face++) {
                RenderState.SetScale(new Vector4(face, IsBlackedOut(_neighbors[face], level) ? 1 : 0, 0, 0));
                targets.Add(RenderState);
            }
        }

        var topInfo = new EntityVertexInfo(EntityVertexType.Wall, false, RenderInfo.SortId, RenderInfo.Alpha);
        targets.Add(new EntityVertexData(corner + new Vector3(0, 0, _height), _topTexture, new Vector4(FaceTop, 0, 0, 0), Vector4.Zero, topInfo));
    }

    public override void DrawShadow() { }
}
