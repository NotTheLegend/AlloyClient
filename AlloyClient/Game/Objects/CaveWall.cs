namespace AlloyClient.Game.Objects;

public sealed class CaveWall : ConnectedObject {

    private const int SideNorth = 0;
    private const int SideEast = 1;
    private const int SideSouth = 2;
    private const int SideWest = 3;

    // these only effect cave walls that are surrounded in cardinal directions
    private const float TopRoughness = 0.22f; // how far the dents go up and down, in tiles
    private const float TopRoughnessSize = 0.35f; // how far apart the dents are
    private const float TopHills = 0.2f; // same two, for whole areas
    private const float TopHillSize = 4.5f;
    private const float TopStretch = 1f; // how far the texture is moved around, in tiles, so its pixels aren't in a perfect grid
    private const float TopStretchSize = 4f;
    private const float TopContrast = 0.6f;

    private Vector3 TopCenter => Roughen(Vector3.UnitZ);

    private Random _random;

    public override bool IsFullWall => true;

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

        AddTipFace(tip, nw, ne, FacingNorth);
        AddTipFace(tip, ne, se, FacingEast);
        AddTipFace(tip, se, sw, FacingSouth);
        AddTipFace(tip, sw, nw, FacingWest);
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

        AddRockFace(leftTop, swTop, sw, leftBase, FacingWest);
        AddRockFace(swTop, seTop, se, sw, FacingSouth);
        AddRockFace(seTop, rightTop, rightBase, se, FacingEast);
        AddTop([leftTop, rightTop, seTop, swTop], leftTop);
    }

    private void BuildL() {
        var corner = new Vector3(-Rand(0, 0.25f), Rand(0, 0.25f), 0);
        var cornerTop = Roughen(new Vector3(Rand(0, 0.15f), -Rand(0, 0.15f), 1));

        AddRockFace(GetVertex(SideNorth, -1, 1), cornerTop, corner, GetVertex(SideNorth, -1, 0), FacingWest);
        AddRockFace(cornerTop, GetVertex(SideEast, 1, 1), GetVertex(SideEast, 1, 0), corner, FacingSouth);
        AddCorner(SideNorth);
        AddTop([
            GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1),
            GetVertex(SideEast, -1, 1), GetVertex(SideEast, 1, 1),
            cornerTop
        ], cornerTop);
    }

    private void BuildLine() {
        AddEdgeFace(SideNorth, -1, SideSouth, -1, FacingWest);
        AddEdgeFace(SideSouth, 1, SideNorth, 1, FacingEast);
        AddTop([GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1), GetVertex(SideSouth, 1, 1), GetVertex(SideSouth, -1, 1)], TopCenter);
    }

    private void BuildT() {
        AddEdgeFace(SideWest, 1, SideEast, 1, FacingSouth);
        AddCorner(SideNorth);
        AddCorner(SideWest);
        AddTop([
            GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1),
            GetVertex(SideEast, -1, 1), GetVertex(SideEast, 1, 1),
            GetVertex(SideWest, 1, 1), GetVertex(SideWest, -1, 1)
        ], TopCenter);
    }

    private void BuildCross() {
        AddCorner(SideNorth);
        AddCorner(SideEast);
        AddCorner(SideSouth);
        AddCorner(SideWest);
        AddTop([
            GetVertex(SideNorth, -1, 1), GetVertex(SideNorth, 1, 1),
            GetVertex(SideEast, -1, 1), GetVertex(SideEast, 1, 1),
            GetVertex(SideSouth, 1, 1), GetVertex(SideSouth, -1, 1),
            GetVertex(SideWest, 1, 1), GetVertex(SideWest, -1, 1)
        ], Roughen(new Vector3(Rand(-0.15f, 0.15f), Rand(-0.15f, 0.15f), 1)));
    }

    private float Rand(float min, float max) => min + _random.NextSingle() * (max - min);
    
    private Vector3 GetVertex(int side, int direction, int height) {
        var x = (int)X;
        var y = (int)Y;
        var worldSide = (side + QuarterTurns) % 4;
        switch (worldSide) { // an edge belongs to the tile south or east of it
            case SideEast: x++; break;
            case SideSouth: y++; break;
        }

        var offset = height == 1 ? GetTopOffset(x, y) : (15 + (x * 1259 ^ y * 2957) % 35) / 100f;
        var along = direction * offset;

        var point = side switch {
            SideNorth => new Vector3(along, -0.5f, height),
            SideEast => new Vector3(0.5f, along, height),
            SideSouth => new Vector3(along, 0.5f, height),
            _ => new Vector3(-0.5f, along, height)
        };

        if (height == 0) {
            return point;
        }

        point.Xy += ToLocal(GetEdgeShift(x, y, worldSide is SideNorth or SideSouth));
        return Roughen(point);
    }

    private static float GetTopOffset(int x, int y) => (3 + (x * 2179 ^ y * 1237) % 35) / 100f;
    
    private static Vector2 GetEdgeShift(int x, int y, bool horizontal) {
        var random = horizontal ? Hash(x * 2, y * 2 + 1) : Hash(x * 2 + 1, y * 2);
        var shift = Snap((random * 2 - 1) * 0.35f * (0.5f - GetTopOffset(x, y))); // less near a corner, so it can't cross the next edge
        return horizontal ? new Vector2(0, shift) : new Vector2(shift, 0);
    }
    
    private static float Snap(float value) => MathF.Round(value * 256) / 256;

    private Vector2 ToLocal(Vector2 direction) => QuarterTurns switch {
        1 => new Vector2(direction.Y, -direction.X),
        2 => -direction,
        3 => new Vector2(-direction.Y, direction.X),
        _ => direction
    };
    
    private Vector3 Roughen(Vector3 point) {
        var world = ToWorld(point);
        var hill = Noise(world.Xy / TopHillSize);
        var bump = Noise(world.Xy / TopRoughnessSize);
        point.Z += (hill * 2 - 1) * TopHills + (bump * 2 - 1) * TopRoughness * hill; // smoother where it's low
        return point;
    }
    
    private static float Hash(int x, int y) {
        var hash = x * 374761393 + y * 668265263;
        hash = (hash ^ hash >> 13) * 1274126177;
        return ((hash ^ hash >> 16) & 1023) / 1023f;
    }
    
    private static float Noise(Vector2 position) {
        var x = (int)position.X;
        var y = (int)position.Y;
        var blend = position - new Vector2(x, y);
        blend *= blend * (new Vector2(3) - 2 * blend); // smooth step
        var north = MathHelper.Lerp(Hash(x, y), Hash(x + 1, y), blend.X);
        var south = MathHelper.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), blend.X);
        return MathHelper.Lerp(north, south, blend.Y);
    }
    
    private void AddEdgeFace(int side1, int direction1, int side2, int direction2, int facing) => AddRockFace(GetVertex(side1, direction1, 1), GetVertex(side2, direction2, 1), GetVertex(side2, direction2, 0), GetVertex(side1, direction1, 0), facing);
    
    private void AddCorner(int side) {
        var next = (side + 1) % 4;
        var end = side is SideNorth or SideEast ? 1 : -1;
        var start = next is SideNorth or SideEast ? -1 : 1;

        if (!IsCornerEnclosed(side)) {
            AddEdgeFace(next, start, side, end, side * 2 + 1); // the diagonal between both sides
            return;
        }

        var point = GetVertex(side, end, 1);
        AddTop([point, GetEnclosedCorner(side), GetVertex(next, start, 1)], point);
    }
    
    private Vector3 GetEnclosedCorner(int side) {
        var corner = side switch {
            SideNorth => new Vector3(0.5f, -0.5f, 1),
            SideEast => new Vector3(0.5f, 0.5f, 1),
            SideSouth => new Vector3(-0.5f, 0.5f, 1),
            _ => new Vector3(-0.5f, -0.5f, 1)
        };

        var world = ToWorld(corner);
        var x = (int)world.X;
        var y = (int)world.Y;
        ReadOnlySpan<Vector2> edges = [ // ends of the four edges, from the corner
            new Vector2(0.5f - GetTopOffset(x, y), 0) + GetEdgeShift(x, y, true),
            new Vector2(0, 0.5f - GetTopOffset(x, y)) + GetEdgeShift(x, y, false),
            new Vector2(GetTopOffset(x - 1, y) - 0.5f, 0) + GetEdgeShift(x - 1, y, true),
            new Vector2(0, GetTopOffset(x, y - 1) - 0.5f) + GetEdgeShift(x, y - 1, false)
        ];

        var move = new Vector2(Hash(x, y) - 0.5f, Hash(y, -x) - 0.5f) * 0.7f;
        for (var i = 0; i < edges.Length; i++) { // keep it between them
            var line = edges[(i + 1) % edges.Length] - edges[i];
            var limit = Vector2.PerpDot(edges[i], line) * 0.7f;
            var distance = Vector2.PerpDot(move, line);
            if (distance > limit) {
                move *= limit / distance;
            }
        }

        corner.Xy += ToLocal(new Vector2(Snap(move.X), Snap(move.Y)));
        return Roughen(corner);
    }

    private void AddTipFace(Vector3 tip, Vector3 p1, Vector3 p2, int facing) => AddTriangle(tip, p1, p2, Vector2.Zero, new Vector2(0, 1), Vector2.One, CurrentTexture, true, facing);
    
    private void AddRockFace(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int facing) {
        var uv1 = new Vector2(1, 0);
        var uv3 = new Vector2(0, 1);

        if (_random.NextSingle() < 0.5f) {
            AddTriangle(p0, p1, p3, Vector2.Zero, uv1, uv3, CurrentTexture, true, facing);
            AddTriangle(p1, p2, p3, uv1, Vector2.One, uv3, CurrentTexture, true, facing);
        } else {
            AddTriangle(p0, p2, p3, Vector2.Zero, Vector2.One, uv3, CurrentTexture, true, facing);
            AddTriangle(p0, p1, p2, Vector2.Zero, uv1, Vector2.One, CurrentTexture, true, facing);
        }
    }
    
    private void AddTop(ReadOnlySpan<Vector3> points, Vector3 center) {
        for (var i = 0; i < points.Length; i++) {
            var next = points[(i + 1) % points.Length];
            AddTriangle(center, points[i], next, GetUV(center), GetUV(points[i]), GetUV(next), CurrentTexture, true, FacingUp, true, TopContrast);
        }

        return;

        Vector2 GetUV(Vector3 point) {
            var world = ToWorld(point).Xy;
            var position = world / TopStretchSize;
            return world + new Vector2(Noise(position), Noise(position + new Vector2(100))) * TopStretch;
        }
    }
}