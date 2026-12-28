namespace AlloyClient.Game.Objects;

/// <summary> Fences, benches and tomb walls: the shape's outline on the ground, joined to the same outline at the top </summary>
public sealed class ConnectedWall : ConnectedObject {

    private enum Side {
        Open, // connects here, nothing to draw
        Through, // goes on in the next tile at both ends
        ToCorner, // ends in an outer corner
        FromCorner,
        BetweenCorners,
        ToInnerCorner,
        FromInnerCorner
    }

    // How far the base goes over the edge of the tile, same as walls in Object.vert. The ground does too (Ground.vert), but less:
    // without this there's a line of it under the wall
    private const float BaseOverlap = 0.0025f;

    /// <param name="Points">
    /// Outline, clockwise. 1 is the indent and 2 the edge of the tile, so the same points do for both the base and the top
    /// </param>
    /// <param name="Sides">Side from each point to the next one</param>
    /// <param name="TopLength">How far down its texture the top's last point is</param>
    private readonly record struct Outline(Vector2[] Points, Side[] Sides, Vector2 TopStart, float TopLength);

    private static readonly Outline[] Outlines = [
        new( // Dot
            [new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)],
            [Side.BetweenCorners, Side.BetweenCorners, Side.BetweenCorners, Side.BetweenCorners],
            new Vector2(0.25f, 0.25f), 0.75f),
        new( // ShortLine
            [new(-1, -2), new(1, -2), new(1, 1), new(-1, 1)],
            [Side.Open, Side.ToCorner, Side.BetweenCorners, Side.FromCorner],
            new Vector2(0.25f, 0), 0.75f),
        new( // L
            [new(-1, -2), new(1, -2), new(1, -1), new(2, -1), new(2, 1), new(-1, 1)],
            [Side.Open, Side.ToInnerCorner, Side.FromInnerCorner, Side.Open, Side.ToCorner, Side.FromCorner],
            new Vector2(0.25f, 0), 0.75f),
        new( // Line
            [new(-1, -2), new(1, -2), new(1, 2), new(-1, 2)],
            [Side.Open, Side.Through, Side.Open, Side.Through],
            new Vector2(0.25f, 0), 1f),
        new( // T
            [new(-1, -2), new(1, -2), new(1, -1), new(2, -1), new(2, 1), new(-2, 1), new(-2, -1), new(-1, -1)],
            [Side.Open, Side.ToInnerCorner, Side.FromInnerCorner, Side.Open, Side.Through, Side.Open, Side.ToInnerCorner, Side.FromInnerCorner],
            new Vector2(0.25f, 0), 0.25f),
        new( // Cross
            [new(-1, -2), new(1, -2), new(1, -1), new(2, -1), new(2, 1), new(1, 1), new(1, 2), new(-1, 2), new(-1, 1), new(-2, 1), new(-2, -1), new(-1, -1)],
            [Side.Open, Side.ToInnerCorner, Side.FromInnerCorner, Side.Open, Side.ToInnerCorner, Side.FromInnerCorner, Side.Open, Side.ToInnerCorner, Side.FromInnerCorner, Side.Open, Side.ToInnerCorner, Side.FromInnerCorner],
            new Vector2(0.25f, 0), 0.25f)
    ];

    public override bool IsFullWall {
        get {
            var props = Properties.ConnectedProperties;
            return Properties.FullOccupy && props.BaseIndent <= 0 && props.Height >= 1;
        }
    }

    protected override void Build() {
        var props = Properties.ConnectedProperties;
        var (points, sides, topStart, topLength) = Outlines[(int)Shape];
        var baseSize = 0.5f - props.BaseIndent;
        var topSize = 0.5f - props.TopIndent;

        Span<Vector3> top = stackalloc Vector3[points.Length];
        for (var i = 0; i < points.Length; i++) {
            top[i] = new Vector3(GetOffset(points[i].X, topSize), GetOffset(points[i].Y, topSize), props.Height);
        }

        for (var i = 0; i < points.Length; i++) {
            if (sides[i] == Side.Open) {
                continue;
            }

            var next = (i + 1) % points.Length;
            var isInnerCorner = sides[i] is Side.ToInnerCorner or Side.FromInnerCorner; // these end inside of the tile
            var overlap = props.BaseIndent <= 0 && !isInnerCorner ? BaseOverlap : 0;
            var (uv0, uv1, uvLast) = GetSideUVs(sides[i], baseSize, topSize);
            AddFace([top[next], top[i], GetBase(points[i], baseSize + overlap), GetBase(points[next], baseSize + overlap)], top[next],
                uv0, uv1, uvLast, CurrentTexture, props.WallRepeat, GetFacing(sides[i], points[i], points[next]));
        }

        if (props.TopTextures.TryGetValue(Shape, out var topTexture)) {
            topTexture.RemovePadding();
        } else {
            topTexture = CurrentTexture;
        }

        // Without an indent these are a full square, with no inner corner left to place the texture by
        if (props.TopIndent == 0 && Shape is (ConnectedShape.T or ConnectedShape.Cross)) {
            top[2] = new Vector3(0.5f, 0.5f, props.Height);
            top[3] = new Vector3(-0.5f, 0.5f, props.Height);
            top = top[..4];
            topLength = 1;
        }

        AddFace(top, new Vector3(0, 0, props.Height), topStart, topStart + new Vector2(0.5f, 0), new Vector2(topStart.X, topLength), topTexture, props.TopRepeat, FacingUp);
    }

    private static int GetFacing(Side side, Vector2 from, Vector2 to) {
        var direction = side switch {
            Side.ToInnerCorner => to, // these two look at the tile on the diagonal
            Side.FromInnerCorner => from,
            _ => new Vector2(to.Y - from.Y, from.X - to.X) // out of the outline
        };
        return Array.IndexOf(Facings, new Vector2i(Math.Sign(direction.X), Math.Sign(direction.Y)));
    }

    private static Vector3 GetBase(Vector2 point, float size) => new(GetOffset(point.X, size), GetOffset(point.Y, size), 0);

    private static float GetOffset(float point, float size) => MathF.Abs(point) > 1 ? point / 4 : point * size;

    /// <summary> Keeps the texture upright on sides that lean in at their ends </summary>
    private static (Vector2, Vector2, Vector2) GetSideUVs(Side side, float baseSize, float topSize) {
        switch (side) {
            case Side.ToInnerCorner:
                return (new Vector2(topSize - 0.5f, 0), Vector2.Zero, new Vector2(baseSize - 0.5f, 1));
            case Side.FromInnerCorner:
                return (new Vector2(1, 0), new Vector2(1.5f - topSize, 0), Vector2.One);
        }

        var lean = baseSize - topSize;
        var start = side switch {
            Side.ToCorner => -lean / (1 - lean),
            Side.BetweenCorners => -lean / (1 - lean * 2),
            _ => 0
        };
        return (Vector2.Zero, new Vector2(1, 0), new Vector2(start, 1));
    }
}