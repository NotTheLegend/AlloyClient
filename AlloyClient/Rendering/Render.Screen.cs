using Alloy.Engine.Graphics;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Rendering;

/// <summary> Condition effects of our own player that change how the whole map looks </summary>
public static partial class Render {

    private const uint ScreenTextureUnit = 5; // the ones before it are set up in Main
    private const float FlashScreenHeight = 600f; // blur sizes are from the Flash client
    private const float BlindGray = 0.05f;
    private const float PausedGray = 1 / 3f;
    private const float DarkStart = 2f; // in tiles
    private const float DarkEnd = 5f;

    private static Texture _screenTexture;
    private static Sampler _screenSampler;

    /// <summary> Has to be called after drawing the map, before the UI </summary>
    public static void DrawScreenEffects(Player player, double time, in Camera camera) {
        if (player == null) {
            return;
        }

        var isDrunk = player.HasConditionEffect(ConditionEffect.Drunk);
        var isDark = player.HasConditionEffect(ConditionEffect.Darkness);
        var gray = player.HasConditionEffect(ConditionEffect.Blind) ? BlindGray : player.HasConditionEffect(ConditionEffect.Paused) ? PausedGray : 0f;
        if (!isDrunk && !isDark && gray == 0) {
            return;
        }

        var screen = Settings.ScreenSize;
        if (screen.X <= 0 || screen.Y <= 0) {
            return;
        }

        CopyScreen(screen);

        var blur = isDrunk ? (20 + 10 * MathF.Sin((float)(time / 1000 % MathHelper.TwoPi))) / 2 * (screen.Y / FlashScreenHeight) : 0f;
        var tileSize = Camera.PixelsPerTile * Settings.CameraZoom;
        var playerPos = camera.WorldToScreen(player.Position, screen);

        _shaderScreen.SetValue("ScreenTexture", _screenSampler);
        _shaderScreen.SetValue("ScreenSize", (Vector2)screen);
        _shaderScreen.SetValue("PlayerPos", new Vector2(playerPos.X, screen.Y - playerPos.Y));
        _shaderScreen.SetValue("BlurRadius", blur);
        _shaderScreen.SetValue("Gray", gray);
        _shaderScreen.SetValue("DarkRange", isDark ? new Vector2(DarkStart, DarkEnd) * tileSize : Vector2.Zero);

        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Blend);
        _defaultVao.Bind();
        _shaderScreen.Apply();
        GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
        GL.Enable(EnableCap.Blend);
    }

    private static void CopyScreen(Vector2i size) {
        if (_screenTexture == null || _screenTexture.Width != size.X || _screenTexture.Height != size.Y) {
            _screenSampler?.Delete();
            _screenTexture?.Delete();
            _screenTexture = new Texture(size.X, size.Y);
            _screenSampler = new Sampler(_screenTexture, TextureFilter.Linear, ScreenTextureUnit);
        }

        _screenTexture.CopyFromScreen();
    }
}
