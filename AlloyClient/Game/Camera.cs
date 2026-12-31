using System.Runtime.InteropServices;
using AlloyClient.Utils;

namespace AlloyClient.Game;

public readonly struct Camera(Vector2 pos, Matrix4 matrix, Matrix4 billboard, Vector2 visibleTiles, int widthOffset) {
    public const float PixelsPerTile = 56f; // tile size in pixels, effects base zoom
    public const float BaseCameraZoom = PixelsPerTile * 2; // the projection is twice as big as the screen

    public const float EntityScale = 5f / 7f; // an 8x8 sprite covers 5/7 of a tile, bars, icons, names and shadows scale with it
    public const float EntityPixel = EntityScale / 40; // unit for bar, icon and name sizes, an 8x8 sprite is 40 of them
    
    public const float OffCenter = 125f / 600; // how far below the middle the player is when it isn't centered, in screen heights. Same as the Flash client

    public static float EntityUiScale => EntityPixel * PixelsPerTile * Settings.CameraZoom; // for ui elements attached to entities, ei chat bubbles and notifications
    
    private const float MaxShake = 0.5f; // in tiles
    private const double ShakeBuildup = 10000;
    private const double ShakeDuration = 12000; // the server never says when to stop

    private static double _shakeStart = -1;

    private static readonly Vector3 DefaultLight = Vector3.Normalize(new Vector3(1, 3, 2)); // same as AS3

    public readonly Vector2 Position = pos;
    public readonly int WidthOffset = widthOffset;
    public readonly Matrix4 Matrix = matrix;
    public readonly DepthMatrix DepthMatrix = new (in matrix);
    public readonly Matrix4 BillboardMatrix = billboard;
    public readonly Vector3 LightDirection = Settings.DynamicLighting ? Vector3.TransformVector(DefaultLight, billboard) : DefaultLight; // dynamic turns with the camera
    public readonly Vector2 VisibleTileRadius = visibleTiles;
    
    // Gets stronger over time, also stops when the map changes
    public static void StartShake() => _shakeStart = Main.GetTime();

    public static void StopShake() => _shakeStart = -1;

    public static Vector2 GetShake() {
        if (_shakeStart < 0) {
            return Vector2.Zero;
        }

        var elapsed = Main.GetTime() - _shakeStart;
        if (elapsed > ShakeDuration) {
            StopShake();
            return Vector2.Zero;
        }

        var strength = (float)Math.Min(elapsed / ShakeBuildup, 1) * MaxShake;
        return new Vector2(Random.Shared.PlusMinus(strength), Random.Shared.PlusMinus(strength));
    }

    public static Camera Update(Vector2 pos, Vector3i viewport, float cameraAngle, float cameraZoom, bool snap, float offCenter = 0) {
        var s = MathF.Sin(-cameraAngle);
        var c = MathF.Cos(-cameraAngle);
        var zoom = BaseCameraZoom * cameraZoom;
        
        var matrix = Matrix4.CreateRotationX(MathHelper.Pi); // world
        matrix *= new Matrix4(new Vector4(1, 0, 0, 0), new Vector4(0, 1, 0, 0), new Vector4(s, -c, -1, 0), new Vector4(-pos.X, pos.Y, -12, 1)) * CreateScaleWithRotationZ(cameraAngle, zoom); // view
        matrix *= Matrix4.CreateOrthographicOffCenter(-viewport.X + viewport.Z, viewport.X + viewport.Z, -viewport.Y, viewport.Y, -10000f, 10000f); // perspective
        matrix.M42 -= offCenter * 2; // the screen goes from -1 to 1
        
        if (snap && viewport is { X: > 0, Y: > 0 }) {
            pos += RoundToNearestPixel(ref matrix, viewport.Xy);
        }
        
        var billboard = Matrix4.Identity;
        billboard[0, 0] = c;
        billboard[0, 1] = -s;
        billboard[1, 0] = s;
        billboard[1, 1] = c;
        
        var visibleTiles = new Vector2((viewport.X - viewport.Z) / zoom, viewport.Y / zoom);
        
        return new Camera(pos, matrix, billboard, visibleTiles, viewport.Z);
    }
    
    private static Vector2 RoundToNearestPixel(ref Matrix4 m, Vector2i viewport) {
        const float nudge = 0.05f; // 1/20 to avoid tile flickering
        var x = (MathF.Round((m.M41 + 1f) * 0.5f * viewport.X) + nudge) / viewport.X * 2f - 1f;
        var y = (MathF.Round((m.M42 + 1f) * 0.5f * viewport.Y) + nudge) / viewport.Y * 2f - 1f;
        var dx = x - m.M41;
        var dy = y - m.M42;
        m.M41 = x;
        m.M42 = y;

        // Screen to world, the camera goes the opposite way of the world
        var det = m.M11 * m.M22 - m.M21 * m.M12;
        return new Vector2(dy * m.M21 - dx * m.M22, dx * m.M12 - dy * m.M11) / det;
    }
    
    public Vector3 ScreenToWorld(in Vector2 mouse, in Vector2i viewport) {
        var mat = Matrix4.Invert(Matrix);

        var x = MathUtils.Map(mouse.X, 0, viewport.X, -1, 1);
        var y = MathUtils.Map(mouse.Y, viewport.Y, 0, -1, 1);
        
        var near = new Vector3(x, y, 0);
        var far = new Vector3(x, y, 1);
        
        near = Vector3.TransformPosition(near, mat);
        far = Vector3.TransformPosition(far, mat);

        var direction = far - near;
        direction.Normalize();

        var z = -near.Z / direction.Z; // Optional z value
        var pos = near + direction * z;
        return pos;
    }
    
    public Vector2i WorldToScreen(in Vector2 position, in Vector2i viewport) => WorldToScreen(new Vector3(position, 0), viewport);

    public Vector2i WorldToScreen(in Vector3 position, in Vector2i viewport) {
        var clipSpace = new Vector4(position, 1f) * Matrix;
        // Nearest pixel, a bit over half so rounding errors don't flip positions right between two
        var x = (int)MathF.Floor((clipSpace.X + 1f) * 0.5f * viewport.X + 0.55f);
        var y = (int)MathF.Floor((1f - clipSpace.Y) * 0.5f * viewport.Y + 0.55f);
        return new Vector2i(x, y);
    }

    private static Matrix4 CreateScaleWithRotationZ(in float angle, in float scale) {
        var cos = MathF.Cos(angle);
        var sin = MathF.Sin(angle);

        var result = Matrix4.Identity;
        result.Row0.X = cos * scale;
        result.Row0.Y = sin * scale;
        result.Row1.X = -sin * scale;
        result.Row1.Y = cos * scale;
        result.Row2.Z = scale;
        
        return result;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public readonly struct DepthMatrix(in Matrix4 m) {
    public readonly float M12 = m.M12;
    public readonly float M22 = m.M22;
    public readonly float M32 = m.M32;
    public readonly float M42 = m.M42;
}