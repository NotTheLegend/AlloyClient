using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class RankTooltip : Tooltip {

    private const int Padding = 8;
    private const int TextWidth = 240;
    private const int FontSize = 18;
    private const int StarSize = 16;
    private const int LineHeight = 22;

    private static readonly ColorTransform Gray = new(0.7f, 0.7f, 0.7f, 1f);

    private int _y = Padding;

    public RankTooltip(int stars) : base(0, 0) {
        var background = AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 4, Shadow));
        AddLine($"You have earned {stars}", Padding);
        _y += 6;
        var howTo = AddText("You can earn more by completing Class Quests.", Padding, FontType.Normal);
        _y += howTo.Height + 8;
        AddChild(new ColorRect(new ColorRectConfig { X = Padding, Y = _y, Width = TextWidth, Height = 2, Color = Color.RGB(0x1C1C1C) }));
        _y += 10;

        var colors = FameUtils.StarTierColors;
        for (var tier = 0; tier < colors.Length; tier++) {
            var min = tier * FameUtils.ClassCount;
            AddStar(Padding, colors[tier]);
            AddLine(min == FameUtils.MaxStars ? $": {min}" : $": {min} - {min + FameUtils.ClassCount - 1}", Padding + StarSize + 2);
        }

        background.Resize(TextWidth + Padding * 2, _y + Padding - (LineHeight - FontSize));
    }

    private void AddLine(string text, int x) {
        var line = AddText(text, x, FontType.Bold);
        AddStar(x + line.Width + 3, Gray);
        _y += LineHeight;
    }

    private SimpleText AddText(string text, int x, FontType fontType) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = _y, FontSize = FontSize, FontType = fontType, Color = Color.RGB(0xB3B3B3), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = TextWidth
    }));

    private void AddStar(int x, ColorTransform color) {
        var star = AddChild(new StarIcon(StarSize, color));
        star.X = x;
        star.Y = _y + (FontSize - StarSize) / 2;
    }
}
