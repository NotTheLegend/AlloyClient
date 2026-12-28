using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class ChoiceTooltip : Tooltip {

    private const int Padding = 8;
    private const int FontSize = 19;
    private const int LineGap = 5;
    private const int IconRows = 6; // in every column
    private const int IconGap = 6;
    private const int ColumnGap = 14;

    public ChoiceTooltip(string[] choices, int selected) : this(choices, [], 0, selected) { }

    // An icon can be null
    public ChoiceTooltip(string[] choices, Sprite[] icons, int iconSize, int selected) : base(0, 0) {
        var background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4, Shadow));
        var hasIcons = icons.Length > 0;
        var rows = hasIcons ? Math.Min(IconRows, choices.Length) : choices.Length;
        var rowHeight = Math.Max(FontSize, iconSize);
        var textX = hasIcons ? iconSize + IconGap : 0;

        var x = Padding;
        var width = 0;
        for (var i = 0; i < choices.Length; i++) {
            if (i > 0 && i % rows == 0) {
                x += width + ColumnGap;
                width = 0;
            }

            var y = Padding + i % rows * (rowHeight + LineGap);
            if (hasIcons && icons[i] != null) {
                var icon = AddChild(icons[i]);
                icon.X = x;
                icon.Y = y;
            }

            var text = AddChild(new SimpleText(new TextConfig {
                Text = choices[i], X = x + textX, Y = y + (rowHeight - FontSize) / 2, FontSize = FontSize, Color = Color.RGB(i == selected ? 0xFFC800u : 0xB3B3B3u), GlowStyle = new GlowStyle(Color.Black, 3)
            }));
            width = Math.Max(width, textX + text.Width);
        }

        background.Resize(x + width + Padding, rows * (rowHeight + LineGap) - LineGap + Padding * 2);
    }
}
