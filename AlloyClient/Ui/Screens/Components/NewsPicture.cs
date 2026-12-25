using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;

namespace AlloyClient.Ui.Screens.Components;

public sealed class NewsPicture : NewsView {

    private const int BarHeight = 33;
    private const int FontSize = 24;
    private const int MinFontSize = 16;
    private const int Margin = 7;
    private const uint TextColor = 0xFFFFFF;

    private readonly SimpleText _title;

    public NewsPicture(NewsItem item, int width, int height) : base(item) {
        AddChild(new ColorRect(new ColorRectConfig { Width = width, Height = height, Color = Color.RGB(NewCharacterScreen.BoxColor) }));
        AddChild(new NewsImage(item.Icon, width, height, Math.Min(width, height) * 3 / 5));
        var bar = AddChild(new ColorRect(new ColorRectConfig { Alpha = 0.8f }));

        var room = width - Margin * 2;
        _title = AddText(item.Title, Margin, 0, FontSize, FontType.Bold, TextColor, room);
        _title.Anchor = UiAnchor.MiddleLeft;
        _title.LayoutStyle(new TextLayout(TextAlign.Center, false));
        _title.SetFontSize(Math.Clamp(FontSize * (room - 1) / _title.TextWidth, MinFontSize, FontSize));
        _title.LayoutStyle(TextAlign.Center); // more than one line if it's still too long

        var barHeight = Math.Max(BarHeight, _title.Height + 6);
        _title.Y = height - barHeight / 2;
        bar.Y = height - barHeight;
        bar.Resize(width, barHeight + 1); // or a bit of the picture can show below it when it's scaled
    }

    protected override void SetTextColor(uint color) => _title.SetColor(Color.RGB(color));

    protected override void ResetTextColor() => SetTextColor(TextColor);
}