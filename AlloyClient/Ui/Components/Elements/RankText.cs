using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

/// <summary> The number of stars a player has </summary>
public sealed class RankText : Sprite {

    public const int TextHeight = 32;

    private const int StarSize = 22;
    private const int Padding = 7;
    private const int Gap = 4;

    public RankText(int stars) {
        var text = new SimpleText(new TextConfig {
            Text = $"{stars}", X = Padding, Y = TextHeight / 2, FontSize = 24, FontType = FontType.Bold, Color = Color.RGB(0xB3B3B3), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.MiddleLeft
        });
        var star = new StarIcon(StarSize, FameUtils.StarsToColor(stars));
        star.X = Padding + text.Width + Gap;
        star.Y = (TextHeight - StarSize) / 2;

        AddChild(new CutEdgeRect(new CutEdgeConfig { Width = star.X + StarSize + Padding, Height = TextHeight, CutX = 4, CutY = 4, Alpha = 0.4f }));
        AddChild(text);
        AddChild(star);
    }
}
