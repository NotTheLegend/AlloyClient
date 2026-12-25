using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class ChoiceTooltip : Tooltip {

    private const int Padding = 8;
    private const int FontSize = 19;
    private const int LineHeight = 24;

    public ChoiceTooltip(string[] choices, int selected) : base(0, 0) {
        var background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4));
        var width = 0;
        for (var i = 0; i < choices.Length; i++) {
            var text = AddChild(new SimpleText(new TextConfig {
                Text = choices[i], X = Padding, Y = Padding + i * LineHeight, FontSize = FontSize, Color = Color.RGB(i == selected ? 0xFFC800u : 0xB3B3B3u), GlowStyle = new GlowStyle(Color.Black, 3)
            }));
            width = Math.Max(width, text.Width);
        }

        background.Resize(width + Padding * 2, (choices.Length - 1) * LineHeight + FontSize + Padding * 2);
    }
}
