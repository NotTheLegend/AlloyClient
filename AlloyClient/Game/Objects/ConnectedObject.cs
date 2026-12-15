using System.Collections.Generic;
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

    private static readonly (ConnectedShape Shape, int Rotation)[] Shapes = BuildShapes();

    private readonly List<VertexConnected> _vertices = [];
    private int _builtConnections = -1;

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
        base.UpdateStats(statData, offset, count);

        if (ConnectType != connectType) {
            Map.ConnectedObjectsChanged = true;
        }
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

    private int GetNeighborSides() => HasNeighbor(0, -1, North) | HasNeighbor(1, 0, East) | HasNeighbor(0, 1, South) | HasNeighbor(-1, 0, West);
    
    private int GetEnclosedCorners() {
        var sides = GetNeighborSides();
        var diagonals = HasNeighbor(1, -1, 1) | HasNeighbor(1, 1, 2) | HasNeighbor(-1, 1, 4) | HasNeighbor(-1, -1, 8);
        return sides & (sides >> 1 | sides << 3) & diagonals;
    }
    
    protected bool IsCornerEnclosed(int side) => (_builtConnections >> 4 + (side + QuarterTurns) % 4 & 1) != 0;

    private int IsConnected(int shift, int side) => (ConnectType >> shift & 15) == 1 ? side : 0;

    private int HasNeighbor(int x, int y, int side) =>
        Map.LookupTile((int)X + x, (int)Y + y, out var tile) && tile.OccupiedObject is ConnectedObject other && other.Type == Type ? side : 0;

    #endregion

    #region Building

    public void AddVertices(List<VertexConnected> targets) {
        var sides = GetConnectedSides();
        var connections = sides | GetEnclosedCorners() << 4;
        if (connections != _builtConnections) {
            _builtConnections = connections;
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
        
        var center = new Vector2((int)X + 0.5f, (int)Y + 0.5f);
        return new Vector3(turned + center, p.Z + Z);
    }
    
    protected void AddTriangle(Vector3 p0, Vector3 p1, Vector3 p2, Vector2 uv0, Vector2 uv1, Vector2 uv2, AtlasData texture, bool repeat, bool vary = false, float contrast = LightContrast) {
        p0 = ToWorld(p0);
        p1 = ToWorld(p1);
        p2 = ToWorld(p2);

        var normal = Vector3.Cross(p1 - p0, p2 - p0);
        if (normal.LengthSquared < 1e-10f) {
            return;
        }

        normal.Normalize();
        _vertices.Add(new VertexConnected(p0, uv0, texture, normal, contrast, repeat, vary));
        _vertices.Add(new VertexConnected(p1, uv1, texture, normal, contrast, repeat, vary));
        _vertices.Add(new VertexConnected(p2, uv2, texture, normal, contrast, repeat, vary));
    }
    
    protected void AddFace(ReadOnlySpan<Vector3> points, Vector3 center, Vector2 uv0, Vector2 uv1, Vector2 uvLast, AtlasData texture, bool repeat) {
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
            AddTriangle(center, points[i], next, GetUV(center), GetUV(points[i]), GetUV(next), texture, repeat);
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