using AlloyClient.Game;

namespace AlloyClient.Ui.MapEditor;

/// <summary> How the map is shown. The angle is the same as <see cref="Settings.CameraAngle"/> in the game </summary>
public readonly struct EditorCamera(Vector2 center, int zoom, float angle, Vector2i screen) {

    public const int DefaultZoom = 100;
    public const int MinZoom = 1;
    public const int MaxZoom = 1000;

    public const int FullTurn = 8; // how many steps it takes
    public const float TurnAngle = MathHelper.TwoPi / FullTurn;

    private const float DefaultTileSize = 8;

    public readonly Vector2 Center = center;
    public readonly int Zoom = zoom;
    public readonly float Angle = angle;
    public readonly Vector2i Screen = screen;

    public float TileSize => DefaultTileSize * Zoom / DefaultZoom; // in pixels

    /// <summary> The same as <see cref="Settings.CameraZoom"/> in the game </summary>
    public float GameZoom => TileSize / Camera.PixelsPerTile;

    private Vector2 Radius {
        get {
            var radius = (Vector2)Screen / 2 / TileSize;
            var sin = MathF.Abs(MathF.Sin(Angle));
            var cos = MathF.Abs(MathF.Cos(Angle));
            return new Vector2(radius.X * cos + radius.Y * sin, radius.X * sin + radius.Y * cos);
        }
    }

    // The visible part of the map, in tiles. While it's turned, the corners of this can't be seen
    public Vector2 Min => Center - Radius;
    public Vector2 Max => Center + Radius;

    public Camera ToGameCamera() => Camera.Update(Center, new Vector3i(Screen.X, Screen.Y, 0), Angle, GameZoom, true);

    public Vector2 ScreenToMap(Vector2i position) => Center + TurnToMap((Vector2)position - (Vector2)Screen / 2) / TileSize;

    /// <summary> Which way something on the screen goes on the map </summary>
    public Vector2 TurnToMap(Vector2 direction) {
        var sin = MathF.Sin(Angle);
        var cos = MathF.Cos(Angle);
        return new Vector2(direction.X * cos - direction.Y * sin, direction.X * sin + direction.Y * cos);
    }

    public Vector2i ScreenToTile(Vector2i position) {
        var map = ScreenToMap(position);
        return new Vector2i((int)MathF.Floor(map.X), (int)MathF.Floor(map.Y));
    }
}
