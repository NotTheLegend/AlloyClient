using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud;

/// <summary> The shadow next to the HUD, it goes from transparent to black. Same as GradientOverlay in the Flash client </summary>
public sealed class HudShadow : Shape {

    public const int ShadowWidth = 12; // 10 in Flash, but its screen is 600 pixels tall

    private const int StripCount = ShadowWidth * 2; // vertices can't blend their colors, so every strip is a bit darker than the last
    private const float StripWidth = (float)ShadowWidth / StripCount;
    private const int StripVertices = 6;

    public HudShadow(int height) {
        TextureId = TextureType.SolidColor;
        MouseEnabled = false;

        var data = GetGraphicsBuffer(StripCount * StripVertices);
        for (var i = 0; i < StripCount; i++) {
            var strip = data.Slice(i * StripVertices, StripVertices);
            var left = i * StripWidth;
            var right = left + StripWidth;

            strip[0].Position = new Vector2(left, 0);
            strip[1].Position = new Vector2(right, 0);
            strip[2].Position = new Vector2(right, height);
            strip[3].Position = new Vector2(left, 0);
            strip[4].Position = new Vector2(right, height);
            strip[5].Position = new Vector2(left, height);

            var color = new Color(Color.Black, (i + 0.5f) / StripCount);
            foreach (ref var vertex in strip) {
                vertex.ColorChannel1 = color;
            }
        }

        SetGraphicsBuffer();
    }
}
