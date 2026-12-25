using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Buttons;

public enum Currency {
    Gold = 0,
    Fame = 1,
    GuildFame = 2
}

public sealed class BuyButton : Sprite {

    private const int Padding = 7;
    private const int IconSize = 18;

    private readonly string _text;
    private readonly int _paddingY;

    private readonly CutEdgeRect _background;
    private readonly SimpleText _label;
    private readonly ObjectRect _icon;

    private bool _isOver;

    public BuyButton(string text, float fontSize, int price, Currency currency, int paddingY = 1) {
        MouseChildren = false;
        TabEnabled = true;
        _text = text;
        _paddingY = paddingY;

        _background = AddChild(new CutEdgeRect(new CutEdgeConfig { CutX = 5, CutY = 5, Color = Color.White }));
        _label = AddChild(new SimpleText(new TextConfig { FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(0x363636), X = Padding, Y = paddingY + 1 }));
        _icon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = GetIcon(currency), Width = IconSize, Height = IconSize }));
        SetPrice(price, currency);

        AddEventListener(MouseEvent.MouseOver, () => SetOver(true));
        AddEventListener(MouseEvent.MouseOut, () => SetOver(false));
    }

    public void SetPrice(int price, Currency currency) {
        var text = $"{_text} {price}".TrimStart();
        _icon.SetTexture(GetIcon(currency));
        if (text == _label.Text) {
            return;
        }

        _label.SetText(text);
        var width = _label.Width + IconSize + Padding * 5 / 2;
        var height = _label.Height + _paddingY * 2;
        _background.Resize(width, height);
        _icon.X = width - Padding - IconSize;
        _icon.Y = (height - IconSize) / 2;
    }

    public void SetState(bool enabled) {
        MouseEnabled = enabled;
        UpdateColor();
    }

    private void SetOver(bool over) {
        _isOver = over;
        UpdateColor();
    }

    private void UpdateColor() => _background.SetColor(Color.RGB(!MouseEnabled ? 0x7F7F7F : _isOver ? 0xFFDC85 : 0xFFFFFFu));

    private static TextureInfo GetIcon(Currency currency) => TextureHelper.FromGameAtlas("lofiObj3", currency switch {
        Currency.GuildFame => 0xE2,
        Currency.Fame => 0xE0,
        _ => 0xE1
    });
}
