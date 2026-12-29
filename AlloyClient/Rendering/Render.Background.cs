using AlloyClient.Game;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Rendering;

/// <summary> What's behind the map, where there are no tiles </summary>
public static partial class Render {

    private const int StarBackground = 1;
    private const int NexusBackground = 2;
    private const double BackgroundLoop = 100_000; // in seconds, floats lose too much precision after that

    /// <param name="type"> From the map, 0 is only black </param>
    public static void DrawBackground(int type, double time, in Camera camera) {
        if (type is not (StarBackground or NexusBackground)) {
            return;
        }

        var screen = Settings.ScreenSize;
        _shaderBackground.SetValue("Type", type);
        _shaderBackground.SetValue("Center", new Vector2(screen.X - camera.WidthOffset, screen.Y) / 2);
        _shaderBackground.SetValue("Scale", Math.Max(screen.Y / FlashScreenHeight, 0.01f));
        _shaderBackground.SetValue("Angle", (float)Settings.CameraAngle);
        _shaderBackground.SetValue("Time", (float)(time / 1000 % BackgroundLoop));

        _defaultVao.Bind();
        _shaderBackground.Apply();
        GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
    }
}
