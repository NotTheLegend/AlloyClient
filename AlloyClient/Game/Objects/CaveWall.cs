namespace AlloyClient.Game.Objects;

/// <summary> Rough rock, where it connects the edges only depend on the tile so they line up with the next wall </summary>
public sealed class CaveWall : ConnectedObject {

    private const int SideNorth = 0;
    private const int SideEast = 1;
    private const int SideSouth = 2;
    private const int SideWest = 3;

    private static readonly Vector3 TopCenter = Vector3.UnitZ;

    private Random _random;

    protected override void Build() {
        _random = new Random(ObjectId); // the rest looks the same again when a neighbor changes it

        switch (Shape) {
            case ConnectedShape.Dot: BuildDot(); break;
            case ConnectedShape.ShortLine: BuildShortLine(); break;
            case ConnectedShape.L: BuildL(); break;
            case ConnectedShape.Line: BuildLine(); break;
            case ConnectedShape.T: BuildT(); break;
            case ConnectedShape.Cross: BuildCross(); break;
        }
    }

    private void BuildDot() {
        var nw = new Vector3(-Rand(0.25f, 0.5f), -Rand(0.25f, 0.5f), 0);
        var ne = new Vector3(Rand(0.25f, 0.5f), -Rand(0.25f, 0.5f), 0);
        var se = new Vector3(Rand(0.25f, 0.5f), Rand(0.25f, 0.5f), 0);
        var sw = new Vector3(-Rand(0.25f, 0.5f), Rand(0.25f, 0.5f), 0);
        var tip = new Vector3(Rand(-0.25f, 0.25f), Rand(-0.25f, 0.25f), 1);

        AddTipFace(tip, nw, ne);
        AddTipFace(tip, ne, se);
        AddTipFace(tip, se, sw);
        AddTipFace(tip, sw, nw);
    }

    private void BuildShortLine() {
        var leftBase = GetVertex(SideNorth, -1, 0);
        var rightBase = GetVertex(SideNorth, 1, 0);
        var leftTop = GetVertex(SideNorth, -1, 1);
        var rightTop = GetVertex(SideNorth, 1, 1);
        var se = new Vector3(Rand(0.25f, 0.5f), Rand(0.25f, 0.5f), 0);
        var sw = new Vector3(-Rand(0.25f, 0.5f), Rand(0.25f, 0.5f), 0);
        var seTop = new Vector3(Rand(0, 0.25f), Rand(0, 0.25f), 0.5f);
        var swTop = new Vector3(-Rand(0, 0.25f), Rand(0, 0.25f), 0.5f);

        AddRockFace(leftTop, swTop, sw, leftBase);
        AddRockFace(swTop, seTop, se, sw);
        AddRockFace(seTop, rightTop, rightBase, se);
        AddRockFace(leftTop, rightTop, seTop, swTop);
    }

    private void BuildL() {
        var corner = new Vector3(-Rand(0, 0.25f), Rand(0, 0.25f), 0);
        var cornerTop = new Vector3(Rand(0, 0.25f), -Rand(0, 0.25f), 1);

        AddRockFace(GetVertex(SideNorth, -1, 1), cornerTop, corner, GetVertex(SideNorth, -1, 0));
        AddRockFace(cornerTop, GetVertex(SideEast, 1, 1), GetVertex(SideEast, 1, 0), corner);
        AddEdgeFace(SideEast, -1, SideNorth, 1);
        AddFace([
            GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1),
            GetVertex(SideEast, -1, 1), GetVertex(SideEast, 1, 1),
            cornerTop
        ], cornerTop, new Vector2(0.2f, 0), new Vector2(0.8f, 0), new Vector2(0, 0.8f), CurrentTexture, true);
    }

    private void BuildLine() {
        AddEdgeFace(SideNorth, -1, SideSouth, -1);
        AddEdgeFace(SideSouth, 1, SideNorth, 1);
        AddRockFace(GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1), GetVertex(SideSouth, 1, 1), GetVertex(SideSouth, -1, 1));
    }

    private void BuildT() {
        AddEdgeFace(SideEast, -1, SideNorth, 1);
        AddEdgeFace(SideWest, 1, SideEast, 1);
        AddEdgeFace(SideNorth, -1, SideWest, -1);
        AddTop([
            GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1),
            GetVertex(SideEast, -1, 1), GetVertex(SideEast, 1, 1),
            GetVertex(SideWest, 1, 1), GetVertex(SideWest, -1, 1)
        ]);
    }

    private void BuildCross() {
        AddEdgeFace(SideEast, -1, SideNorth, 1);
        AddEdgeFace(SideSouth, 1, SideEast, 1);
        AddEdgeFace(SideWest, 1, SideSouth, -1);
        AddEdgeFace(SideNorth, -1, SideWest, -1);
        AddTop([
            GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1),
            GetVertex(SideEast, -1, 1), GetVertex(SideEast, 1, 1),
            GetVertex(SideSouth, 1, 1), GetVertex(SideSouth, -1, 1),
            GetVertex(SideWest, 1, 1), GetVertex(SideWest, -1, 1)
        ]);
    }

    private float Rand(float min, float max) => min + _random.NextSingle() * (max - min);

    /// <summary> Point on the edge shared with the next tile, both walls get the same one </summary>
    /// <param name="direction">-1 is west or north of the edge's middle, 1 is east or south</param>
    /// <param name="height">0 = on the ground, 1 = top</param>
    private Vector3 GetVertex(int side, int direction, int height) {
        var x = (int)X;
        var y = (int)Y;
        switch ((side + QuarterTurns) % 4) { // an edge belongs to the tile south or east of it
            case SideEast: x++; break;
            case SideSouth: y++; break;
        }

        var offset = height == 1 ? 3 + (x * 2179 ^ y * 1237) % 35 : 15 + (x * 1259 ^ y * 2957) % 35;
        var along = direction * offset / 100f;

        return side switch {
            SideNorth => new Vector3(along, -0.5f, height),
            SideEast => new Vector3(0.5f, along, height),
            SideSouth => new Vector3(along, 0.5f, height),
            _ => new Vector3(-0.5f, along, height)
        };
    }

    /// <summary> Side of the wall, between two edges that connect </summary>
    private void AddEdgeFace(int side1, int direction1, int side2, int direction2) =>
        AddRockFace(GetVertex(side1, direction1, 1), GetVertex(side2, direction2, 1), GetVertex(side2, direction2, 0), GetVertex(side1, direction1, 0));

    private void AddTipFace(Vector3 tip, Vector3 p1, Vector3 p2) =>
        AddTriangle(tip, p1, p2, Vector2.Zero, new Vector2(0, 1), Vector2.One, CurrentTexture, true);

    /// <summary> Not flat, so it's folded along one of its diagonals </summary>
    private void AddRockFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3) {
        var uv1 = new Vector2(1, 0);
        var uv3 = new Vector2(0, 1);

        if (_random.NextSingle() < 0.5f) {
            AddTriangle(p0, p1, p3, Vector2.Zero, uv1, uv3, CurrentTexture, true);
            AddTriangle(p1, p2, p3, uv1, Vector2.One, uv3, CurrentTexture, true);
        } else {
            AddTriangle(p0, p2, p3, Vector2.Zero, Vector2.One, uv3, CurrentTexture, true);
            AddTriangle(p0, p1, p2, Vector2.Zero, uv1, Vector2.One, CurrentTexture, true);
        }
    }

    private void AddTop(ReadOnlySpan<Vector3> points) =>
        AddFace(points, TopCenter, Vector2.Zero, new Vector2(0.2f, 0), new Vector2(0, 0.2f), CurrentTexture, true);
}