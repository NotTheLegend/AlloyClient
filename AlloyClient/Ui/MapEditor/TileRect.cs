namespace AlloyClient.Ui.MapEditor;

public readonly record struct TileRect(int X, int Y, int Width, int Height) {

    public int Right => X + Width; // the first one after it
    public int Bottom => Y + Height;

    public Vector2i Position => new(X, Y);

    /// <summary> Includes both of them </summary>
    public static TileRect FromCorners(Vector2i a, Vector2i b) {
        var x = Math.Min(a.X, b.X);
        var y = Math.Min(a.Y, b.Y);
        return new TileRect(x, y, Math.Max(a.X, b.X) - x + 1, Math.Max(a.Y, b.Y) - y + 1);
    }

    public bool Contains(Vector2i tile) => tile.X >= X && tile.X < Right && tile.Y >= Y && tile.Y < Bottom;

    public TileRect Move(Vector2i offset) => this with { X = X + offset.X, Y = Y + offset.Y };
}
