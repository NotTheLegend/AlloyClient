using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens;

public class CreditsScreen : ScreenBase {

    private const int LineY = 100;
    private const int LineSize = 3;
    private const int FooterHeight = 95;
    private const int TitleHeight = 32;
    private const int NamesHeight = 38;
    private const int SectionGap = 24;
    private const int NameGap = 36;
    private const uint TitleColor = 0xB3B3B3;

    // The same names as in README.md
    private static readonly (string Title, (string Name, string Url)[] People)[] Sections = [
        ("Developed by", [("Link", "https://github.com/NotTheLegend")]),
        ("With help from", [("Zolmex", "https://github.com/Zolmex"), ("HaloC", "https://github.com/HaloCelsius"), ("Animus", "https://github.com/animusDS")]),
        ("With minor contributions from", [("Cuckson", "https://github.com/Cuckson"), ("patpot", "https://github.com/patpot"), ("xWass", "https://github.com/xWass"), ("runes", ""), ("minuie", "https://github.com/minuie")]),
        ("Special thanks to", [("Slendergo", "https://github.com/Slendergo/"), ("akseli", "")])
    ];

    private readonly ColorRect _line = new(new ColorRectConfig { Y = LineY, Height = LineSize, Color = Color.RGB(0x545454) });
    private readonly SimpleText _title;
    private readonly Container _content = new();
    private readonly int _contentHeight;
    private readonly MenuBarButton _closeButton;

    public CreditsScreen() {
        AddChild(_line);
        _title = AddChild(CreateText("Credits", 43, TitleColor));
        _title.Anchor = UiAnchor.Middle;

        AddChild(_content);
        foreach (var (title, people) in Sections) {
            var text = _content.AddChild(CreateText(title, 22, TitleColor));
            text.X = -text.Width / 2;
            text.Y = _contentHeight;

            var names = _content.AddChild(CreateNames(people));
            names.X = -names.Width / 2;
            names.Y = _contentHeight + TitleHeight;
            _contentHeight += TitleHeight + NamesHeight + SectionGap;
        }
        _contentHeight -= SectionGap;

        _closeButton = AddChild(new MenuBarButton("close", 55, () => ScreenManager.FadeTo(new TitleScreen())));
        _closeButton.Anchor = UiAnchor.Middle;
    }

    private static Container CreateNames((string Name, string Url)[] people) {
        var names = new Container();
        var x = 0;
        foreach (var (name, url) in people) {
            DisplayObject text = url == "" ? CreateText(name, 29, 0xFFFFFF) : new TextButton(new TextButtonConfig { Text = name, FontSize = 29, GlowStyle = new GlowStyle(Color.Black, 3), OnClicked = () => WebUtils.OpenInBrowser(url) });
            text.X = x;
            names.AddChild(text);
            x += text.Width + NameGap;
        }
        return names;
    }

    private static SimpleText CreateText(string text, int fontSize, uint color) => new(new TextConfig { Text = text, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3) });

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        var top = (int)((LineY + LineSize) * scale.Y);

        _line.Resize(args.Width, (int)(LineSize * scale.Y));
        _line.Y = (int)(LineY * scale.Y);

        _title.Scale = scale;
        _title.X = args.Width / 2;
        _title.Y = (int)(48 * scale.Y);

        _content.Scale = scale;
        _content.X = args.Width / 2;
        _content.Y = top + (int)(args.Height - top - (FooterHeight + _contentHeight) * scale.Y) / 2;

        _closeButton.Scale = scale;
        _closeButton.X = args.Width / 2;
        _closeButton.Y = args.Height - (int)(MenuBar.CenterY * scale.Y);

        base.OnResize(args);
    }
}
