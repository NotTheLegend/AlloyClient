using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class TextTooltip : Tooltip {

    private const int Padding = 8;
    private const int TitleGap = 11;

    public TextTooltip(string message, int maxWidth) : this("", message, maxWidth) { }

    public TextTooltip(string title, string message, int maxWidth) : base(0, 0) {
        var background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4, Shadow));
        var titleText = AddText(title, 27, FontType.Bold, 0xFFFFFF, maxWidth);
        var messageText = AddText(message, 19, FontType.Normal, 0xB3B3B3, maxWidth);
        var gap = title == "" || message == "" ? 0 : TitleGap;
        messageText.Y += titleText.Height + gap;
        background.Resize(Math.Max(titleText.Width, messageText.Width) + Padding * 2, titleText.Height + gap + messageText.Height + Padding * 2);
    }

    private SimpleText AddText(string text, int fontSize, FontType fontType, uint color, int maxWidth) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = Padding, Y = Padding, FontSize = fontSize, FontType = fontType, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = maxWidth
    }));
}