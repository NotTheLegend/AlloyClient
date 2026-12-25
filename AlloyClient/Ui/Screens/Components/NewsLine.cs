using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;

namespace AlloyClient.Ui.Screens.Components;

public sealed class NewsLine : NewsView {

    private const int MinHeight = 69;
    private const int IconSize = 58;
    private const int TextX = 70;
    private const int TagLineY = 32;
    private const uint TextColor = 0xB3B3B3;

    private readonly SimpleText _title;
    private readonly SimpleText _tagLine;
    private readonly SimpleText _age;

    public NewsLine(NewsItem item, int width) : base(item) {
        var hitArea = AddChild(new ColorRect(new ColorRectConfig { Alpha = 0 }));

        _age = AddText(GetAge(item.Date), width, 2, 21, FontType.Normal, TextColor);
        _age.Anchor = UiAnchor.TopRight;
        _title = AddText(item.Title, TextX, 0, 24, FontType.Normal, TextColor, width - TextX - _age.Width - 10);
        _tagLine = AddText(item.TagLine, TextX, Math.Max(TagLineY, _title.Height), 19, FontType.Normal, TextColor, width - TextX);

        var height = Math.Max(MinHeight, _tagLine.Y + _tagLine.Height + 5);
        hitArea.Resize(width, height);
        AddChild(new NewsImage(item.Icon, IconSize, IconSize, IconSize)).Y = (MinHeight - IconSize) / 2;
    }

    protected override void SetTextColor(uint color) {
        _title.SetColor(Color.RGB(color));
        _tagLine.SetColor(Color.RGB(color));
        _age.SetColor(Color.RGB(color));
    }

    protected override void ResetTextColor() => SetTextColor(TextColor);

    private static string GetAge(int date) => date == 0 ? "" : (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - date) switch {
        <= 0 => "now",
        < 60 and var seconds => $"{seconds} secs",
        < 60 * 60 and var seconds => $"{seconds / 60} mins",
        < 60 * 60 * 24 and var seconds => $"{seconds / (60 * 60)} hours",
        var seconds => $"{seconds / (60 * 60 * 24)} days"
    };
}