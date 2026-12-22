using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Buttons;

public enum Currency {
    Gold = 0,
    Fame = 1
}

public sealed class BuyButton : Sprite {

    private const int Padding = 7;
    private const int IconSize = 18;

    public BuyButton(string text, float fontSize, int price, Currency currency) {
        MouseChildren = false;

        var label = new SimpleText(new TextConfig { Text = $"{text} {price}", FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(0x363636), X = Padding, Y = 2 });
        var width = label.Width + IconSize + Padding * 5 / 2;
        var height = label.Height + 2;

        var background = AddChild(new CutEdgeRect(new CutEdgeConfig { Width = width, Height = height, CutX = 5, CutY = 5, Color = Color.White }));
        AddChild(label);
        AddChild(new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.FromGameAtlas("lofiObj3", currency == Currency.Fame ? 0xE0 : 0xE1), X = width - Padding - IconSize, Y = (height - IconSize) / 2, Width = IconSize, Height = IconSize
        }));

        AddEventListener(MouseEvent.MouseOver, () => background.SetColor(Color.RGB(0xFFDC85)));
        AddEventListener(MouseEvent.MouseOut, () => background.SetColor(Color.White));
    }
}