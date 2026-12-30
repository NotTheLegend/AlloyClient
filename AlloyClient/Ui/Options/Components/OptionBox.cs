using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Options.Components;

public sealed class OptionBox : Sprite {

    public const int BoxWidth = 107;
    public const int BoxHeight = 43;

    private const int FontSize = 21;
    private const int Margin = 8;
    private const uint FillColor = 0x333333;
    private const uint OutlineColor = 0x444444;
    private const uint ActiveColor = 0xB3B3B3;

    public bool IsActive { get; private set; }

    private readonly CutEdgePanel _background;
    private readonly SimpleText _text;
    private bool _isOver;

    public OptionBox(int cut) {
        MouseChildren = false;
        TabEnabled = true;
        _background = AddChild(new CutEdgePanel(FillColor, OutlineColor, 3, cut, new DropShadow(8)));
        _background.Resize(BoxWidth, BoxHeight);
        _text = AddChild(new SimpleText(new TextConfig { FontSize = FontSize, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = BoxWidth, Layout = new TextLayout(TextAlign.Center, false) }));

        AddEventListener(MouseEvent.MouseOver, () => SetOver(true));
        AddEventListener(MouseEvent.MouseOut, () => SetOver(false));
    }

    public void SetText(string text) {
        _text.SetText(text);
        _text.SetFontSize(FontSize);
        var fontSize = FontSize * Math.Min(1f, (BoxWidth - Margin * 2) / _text.TextWidth); // some key names are long
        _text.SetFontSize(fontSize);
        _text.Y = (int)(BoxHeight - fontSize) / 2;
    }

    public void SetActive(bool isActive) {
        IsActive = isActive;
        UpdateOutline();
    }

    private void SetOver(bool isOver) {
        _isOver = isOver;
        UpdateOutline();
    }

    private void UpdateOutline() => _background.SetColors(FillColor, IsActive || _isOver ? ActiveColor : OutlineColor);
}
