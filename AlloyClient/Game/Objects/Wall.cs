using System.Collections.Generic;
using System.Runtime.InteropServices;
using AlloyClient.Assets;
using AlloyClient.Networking.Structs.DataObjects;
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

    private static readonly Dictionary<AtlasData, bool> SeeThroughTextures = [];

    private AtlasData _sideTexture;
    private AtlasData _topTexture;
    private bool? _isSeeThrough; // null until it's needed

    /// <summary> Has holes, like the ones made of spider webs. What's behind or under it can be seen </summary>
    public bool IsSeeThrough => _isSeeThrough ??= HasHoles(_sideTexture) || HasHoles(_topTexture);

    /// <summary> Drawn together with the rest of its chunk, unless it changes all the time. See <see cref="WallChunkRenderer"/> </summary>
    public bool IsOnGpu => Scenery != null && !IsAnimated;

    private readonly MapTile[] _neighbors = new MapTile[FaceSides.Length]; // same order, null outside the map
    private Vector2i? _neighborsOf; // the tile they were looked up from

    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        RenderState.SetTexture(texture);
        _sideTexture = texture;
        _isSeeThrough = null;
    }

    /// <param name="texture"> Without padding </param>
    private static bool HasHoles(AtlasData texture) {
        if (!texture.HasArea) {
            return true;
        }

        if (!SeeThroughTextures.TryGetValue(texture, out var hasHoles)) {
            var pixels = Main.Atlas.Textures.GetPixels(texture.Index, texture.RawU(), texture.RawV(), texture.RawW(), texture.RawH());
            hasHoles = SeeThroughTextures[texture] = Array.Exists(pixels, pixel => pixel.A < 128); // the same ones that Object.frag discards
        }

        return hasHoles;
    }
    
    public override Color GetDominateColor() => TextureData.TopTexture.DominantColor;
    
    protected override void InitRenderState() {
        RenderInfo = new EntityVertexInfo(EntityVertexType.Wall, true);
        HeightOffset = -_height; // text shows up on top
        
        SetTexture(CurrentTexture, false);

        _topTexture = TextureData.GetTopTexture();
        _topTexture.RemovePadding();
        _isSeeThrough = null;
    }

    public override void UpdateDepth(in Matrix4 matrix) {
        Vector3.TransformPerspective(new Vector3(TileCorner + new Vector2(0.5f), 0), matrix, out var pos);
        RenderInfo.SortId = 0.5f + 0.4f * pos.Y + DepthOffset;
    }

    public override void UpdateStats(StatData[] statData, int offset, int count) {
        var size = Size;
        var texture = _sideTexture;
        var wasAnimated = IsAnimated;
        base.UpdateStats(statData, offset, count);

        if (Size != size || IsAnimated != wasAnimated || !IsAnimated && !_sideTexture.Equals(texture)) {
            OnLookChanged();
        }
    }

    /// <summary> Uploads it again, and the walls next to it: what they show depends on this one </summary>
    public void OnLookChanged() {
        Scenery?.SetWallsDirty();
        foreach (var side in FaceSides) {
            if (Map.LookupTile(new Vector2i((int)X, (int)Y) + side, out var tile)) {
                (tile.OccupiedObject as Wall)?.Scenery?.SetWallsDirty();
            }
        }
    }

    /// <summary> Has to be called when the tiles around it aren't the same ones anymore </summary>
    public void ResetNeighbors() => _neighborsOf = null;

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

    /// <summary> Sides against another wall or a tile we haven't seen are plain black, there's nothing to see them from. Unless that wall has holes </summary>
    private static bool IsBlackedOut(MapTile neighbor, int level) {
        if (neighbor == null || neighbor.Type == Const.DefaultTile) {
            return true;
        }

        return neighbor.OccupiedObject is Wall { IsSeeThrough: false } wall && level < wall._height; // higher walls still show above lower ones
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        if (!IsOnGpu) {
            AddFaces(targets);
        }
    }

    /// <summary> These don't depend on the camera, the shader finds out their depth </summary>
    public void AddStaticFaces(List<EntityVertexData> targets) {
        var start = targets.Count;
        AddFaces(targets);
        foreach (ref var face in CollectionsMarshal.AsSpan(targets)[start..]) {
            face.SetGroundDepth(DepthOffset);
        }
    }

    private void AddFaces(List<EntityVertexData> targets) {
        var corner = new Vector3(TileCorner, Z); // the shader builds the faces from the tile's corner

        RenderState.SetInfo(RenderInfo);
        FindNeighbors();
        var size = SizeRatio;
        
        for (var level = 0; level < _height; level++) {
            RenderState.SetPosition(corner + new Vector3(0, 0, level * size));
            for (var face = FaceFront; face <= FaceRight; face++) {
                RenderState.SetScale(new Vector4(face, !HasMoved && IsBlackedOut(_neighbors[face], level) ? 1 : 0, size, 0));
                targets.Add(RenderState);
            }
        }

        var topInfo = new EntityVertexInfo(EntityVertexType.Wall, false, RenderInfo.SortId, RenderInfo.Alpha);
        targets.Add(new EntityVertexData(corner + new Vector3(0, 0, _height * size), _topTexture, new Vector4(FaceTop, 0, size, 0), Vector4.Zero, topInfo));
    }

    public override void DrawShadow() { }
}
