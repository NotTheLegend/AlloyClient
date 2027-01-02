using System.Collections.Generic;
using AlloyClient.AssetLibraries;
using AlloyClient.Assets;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public enum ConnectedShape {
    Dot,
    ShortLine, // north
    L, // north, east
    Line, // north, south
    T, // north, east, west
    Cross
}

public abstract class ConnectedObject : Entity {

    private const int North = 1;
    private const int East = 2;
    private const int South = 4;
    private const int West = 8;

    private const float LightContrast = 0.25f;

    // Where a face looks at, clockwise from north. Diagonals are the odd ones
    protected const int FacingNorth = 0;
    protected const int FacingEast = 2;
    protected const int FacingSouth = 4;
    protected const int FacingWest = 6;
    protected const int FacingUp = -1; // never blacked out

    protected static readonly Vector2i[] Facings = [new(0, -1), new(1, -1), new(1, 0), new(1, 1), new(0, 1), new(-1, 1), new(-1, 0), new(-1, -1)];

    // The tiles around the one that's being checked, in the order of Facings. Shared, it's only needed for a moment
    private static readonly MapTile[] Neighbors = new MapTile[Facings.Length];

    private static readonly (ConnectedShape Shape, int Rotation)[] Shapes = BuildShapes();

    private readonly List<VertexConnected> _vertices = [];
    private int _builtConnections = -1;
    private int _hiddenSides; // one bit for each of Facings

    protected ConnectedShape Shape;
    protected int QuarterTurns; // clockwise

    public override ModelType ModelType => ModelType.Connected;

    private static (ConnectedShape, int)[] BuildShapes() {
        var shapes = new (ConnectedShape, int)[16];
        ReadOnlySpan<int> sides = [0, North, North | East, North | South, North | East | West, North | East | South | West];

        for (var shape = 0; shape < sides.Length; shape++) {
            for (var turns = 3; turns >= 0; turns--) { // backwards, so shapes that look the same turned around get the lowest one
                var turned = sides[shape] << turns;
                shapes[(turned | turned >> 4) & 15] = ((ConnectedShape)shape, turns);
            }
        }

        return shapes;
    }

    protected override void InitRenderState() => SetTexture(TextureData.GetTexture(true), false);

    public override void SetTexture(AtlasData texture, bool attackFrame) {
        texture.RemovePadding();
        CurrentTexture = texture;
    }

    public override Color GetDominateColor() {
        TextureData.GetTexture(out var color);
        return color;
    }

    public override void UpdateStats(StatData[] statData, int offset, int count) {
        var connectType = ConnectType;
        var size = Size;
        base.UpdateStats(statData, offset, count);

        if (ConnectType != connectType) {
            Map.ConnectedObjectsChanged = true;
        }

        if (Size != size) {
            ResetVertices();
        }
    }

    public override bool Update(double time, double dt) {
        var position = Position;
        var exists = base.Update(time, dt);
        if (Position != position) {
            ResetVertices();
        }

        return exists;
    }

    private void ResetVertices() {
        _builtConnections = -1;
        Map.ConnectedObjectsChanged = true;
    }

    public override void Draw(List<EntityVertexData> targets, double time) { }

    public override void DrawShadow() { }

    #region Connections

    private int GetConnectedSides() {
        if (ConnectType != 0) {
            return IsConnected(24, North) | IsConnected(16, East) | IsConnected(8, South) | IsConnected(0, West);
        }

        return GetNeighborSides();
    }

    private int GetNeighborSides() => HasNeighbor(FacingNorth, North) | HasNeighbor(FacingEast, East) | HasNeighbor(FacingSouth, South) | HasNeighbor(FacingWest, West);
    
    private int GetEnclosedCorners() {
        var sides = GetNeighborSides();
        var diagonals = HasNeighbor(1, 1) | HasNeighbor(3, 2) | HasNeighbor(5, 4) | HasNeighbor(7, 8);
        return sides & (sides >> 1 | sides << 3) & diagonals;
    }
    
    protected bool IsCornerEnclosed(int side) => (_builtConnections >> 4 + (side + QuarterTurns) % 4 & 1) != 0;

    private int IsConnected(int shift, int side) => (ConnectType >> shift & 15) == 1 ? side : 0;

    private int HasNeighbor(int facing, int side) => Neighbors[facing]?.OccupiedObject is ConnectedObject other && other.Type == Type ? side : 0;

    private void FindNeighbors() {
        var position = new Vector2i((int)X, (int)Y);
        for (var i = 0; i < Facings.Length; i++) {
            Neighbors[i] = Map.LookupTile(position + Facings[i]);
        }
    }

    /// <summary> Fills its tile up to the height of a <see cref="Wall"/>, unlike fences and benches </summary>
    public abstract bool IsFullWall { get; }

    /// <summary> Same as the sides of a <see cref="Wall"/>: black against other walls and tiles we haven't seen </summary>
    private int GetHiddenSides() {
        if (!IsFullWall || HasMoved) {
            return 0;
        }

        var hidden = 0;
        for (var i = 0; i < Facings.Length; i++) {
            var tile = Neighbors[i];
            var isUnknown = tile == null || tile.Type == Const.DefaultTile;
            var isDiagonal = i % 2 != 0; // walls there only touch a corner, they don't cover anything
            if (isUnknown || !isDiagonal && tile.OccupiedObject is Wall { IsSeeThrough: false } or ConnectedObject { IsFullWall: true }) {
                hidden |= 1 << i;
            }
        }

        return hidden;
    }

    #endregion

    #region Building

    public void AddVertices(List<VertexConnected> targets) {
        FindNeighbors();
        var sides = GetConnectedSides();
        var hidden = GetHiddenSides();
        var connections = sides | GetEnclosedCorners() << 4 | hidden << 8;
        if (connections != _builtConnections) {
            _builtConnections = connections;
            _hiddenSides = hidden;
            (Shape, QuarterTurns) = Shapes[sides];
            _vertices.Clear();
            Build();
        }

        targets.AddRange(_vertices);
    }
    
    protected abstract void Build();

    protected Vector3 ToWorld(Vector3 p) {
        var turned = QuarterTurns switch {
            1 => new Vector2(-p.Y, p.X),
            2 => new Vector2(-p.X, -p.Y),
            3 => new Vector2(p.Y, -p.X),
            _ => p.Xy
        };
        
        var center = TileCorner + new Vector2(0.5f);
        return new Vector3(turned * SizeRatio + center, p.Z * SizeRatio + Z);
    }
    
    /// <param name="facing"> Before turning it, like the points </param>
    protected void AddTriangle(Vector3 p0, Vector3 p1, Vector3 p2, Vector2 uv0, Vector2 uv1, Vector2 uv2, AtlasData texture, bool repeat, int facing, bool vary = false, float contrast = LightContrast) {
        p0 = ToWorld(p0);
        p1 = ToWorld(p1);
        p2 = ToWorld(p2);

        var normal = Vector3.Cross(p1 - p0, p2 - p0);
        if (normal.LengthSquared < 1e-10f) {
            return;
        }

        normal.Normalize();
        var isBlackedOut = facing != FacingUp && (_hiddenSides >> (facing + QuarterTurns * 2) % 8 & 1) != 0;
        _vertices.Add(new VertexConnected(p0, uv0, texture, normal, contrast, repeat, vary, isBlackedOut));
        _vertices.Add(new VertexConnected(p1, uv1, texture, normal, contrast, repeat, vary, isBlackedOut));
        _vertices.Add(new VertexConnected(p2, uv2, texture, normal, contrast, repeat, vary, isBlackedOut));
    }
    
    protected void AddFace(ReadOnlySpan<Vector3> points, Vector3 center, Vector2 uv0, Vector2 uv1, Vector2 uvLast, AtlasData texture, bool repeat, int facing) {
        var origin = points[0];
        var u = points[1] - origin;
        var v = points[^1] - origin;
        var uu = Vector3.Dot(u, u);
        var uv = Vector3.Dot(u, v);
        var vv = Vector3.Dot(v, v);
        var det = uu * vv - uv * uv;
        if (det < 1e-10f) {
            return;
        }

        for (var i = 0; i < points.Length; i++) {
            var next = points[(i + 1) % points.Length];
            AddTriangle(center, points[i], next, GetUV(center), GetUV(points[i]), GetUV(next), texture, repeat, facing);
        }

        return;

        Vector2 GetUV(Vector3 point) {
            var offset = point - origin;
            var pu = Vector3.Dot(offset, u);
            var pv = Vector3.Dot(offset, v);
            return uv0 + (uv1 - uv0) * ((pu * vv - pv * uv) / det) + (uvLast - uv0) * ((pv * uu - pu * uv) / det);
        }
    }

    #endregion
}