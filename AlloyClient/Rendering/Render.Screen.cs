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
    private const float DrowningAlpha = 0.75f;

    private static RenderTarget _screenTarget;
    private static Sampler _screenSampler;
    private static bool _hasScreenEffects; // of the frame being drawn

    /// <summary> Has to be called before drawing the map. With any effect on, it's drawn on a render target instead of the window </summary>
    public static void StartScreenEffects(Player player) {
        var screen = Settings.ScreenSize;
        _hasScreenEffects = screen.X > 0 && screen.Y > 0 && player != null &&
                            (player.HasConditionEffect(ConditionEffect.Drunk) || player.HasConditionEffect(ConditionEffect.Darkness) ||
                             player.HasConditionEffect(ConditionEffect.Blind) || player.HasConditionEffect(ConditionEffect.Paused) ||
                             player.OxygenBar is >= 0 and < Player.LowOxygen || player.GetHurt(Main.GetTime()) > 0);
        if (!_hasScreenEffects) {
            return;
        }

        ResizeScreenTarget(screen);
        _screenTarget.Bind();
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
    }

    /// <summary> Has to be called after drawing the map, before the UI. Puts the map on the window if it was drawn on the render target </summary>
    public static void DrawScreenEffects(Player player, double time, in Camera camera) {
        if (!_hasScreenEffects) {
            return;
        }

        using var _ = AlloyTrace.Measure(ClientEvents.ScreenEffects);
        RenderTarget.Unbind();

        var screen = Settings.ScreenSize;
        var isDrunk = player.HasConditionEffect(ConditionEffect.Drunk);
        var isDark = player.HasConditionEffect(ConditionEffect.Darkness);
        var gray = player.HasConditionEffect(ConditionEffect.Blind) ? BlindGray : player.HasConditionEffect(ConditionEffect.Paused) ? PausedGray : 0f;
        var blur = isDrunk ? (20 + 10 * MathF.Sin((float)(time / 1000 % MathHelper.TwoPi))) / 2 * (screen.Y / FlashScreenHeight) : 0f;
        var tileSize = Camera.PixelsPerTile * Settings.CameraZoom;
        var playerPos = camera.WorldToScreen(player.Position, screen);

        _shaderScreen.SetValue("ScreenTexture", _screenSampler);
        _shaderScreen.SetValue("ScreenSize", (Vector2)screen);
        _shaderScreen.SetValue("PlayerPos", new Vector2(playerPos.X, screen.Y - playerPos.Y));
        _shaderScreen.SetValue("BlurRadius", blur);
        _shaderScreen.SetValue("Gray", gray);
        _shaderScreen.SetValue("DarkRange", isDark ? new Vector2(DarkStart, DarkEnd) * tileSize : Vector2.Zero);

        _shaderScreen.SetValue("Drowning", player.GetDrowning(time) * DrowningAlpha);
        _shaderScreen.SetValue("Hurt", player.GetHurt(time));
        _shaderScreen.SetValue("MapWidth", (float)(screen.X - camera.WidthOffset));

        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.Blend);
        _defaultVao.Bind();
        _shaderScreen.Apply();
        GL.DrawArrays(PrimitiveType.Triangles, 0, 3);
        GL.Enable(EnableCap.Blend);
    }

    private static void ResizeScreenTarget(Vector2i size) {
        if (_screenTarget != null && _screenTarget.Texture.Width == size.X && _screenTarget.Texture.Height == size.Y) {
            return;
        }

        _screenSampler?.Delete();
        _screenTarget?.Delete();
        _screenTarget = new RenderTarget(size.X, size.Y);
        _screenSampler = new Sampler(_screenTarget.Texture, TextureFilter.Linear, ScreenTextureUnit);
    }
}
