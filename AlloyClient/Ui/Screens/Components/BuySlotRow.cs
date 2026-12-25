using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class BuySlotRow : CharacterRow {

    private const int CircleSize = 51;
    private const int PlusSize = 21;
    private const int PlusThickness = 5;
    private const uint BackgroundColor = 0x1F1F1F;

    public BuySlotRow(int slot, int price) : base(BackgroundColor, 0x424242, $"Buy {GetOrdinal(slot)} Character Slot") {
        const int centerX = IconWidth / 2;
        const int centerY = RowHeight / 2;
        AddChild(new Ellipse(new EllipseConfig { X = centerX, Y = centerY, DiameterX = CircleSize, DiameterY = CircleSize, OutlineSize = 1, Color = Color.RGB(0x3B3536), OutlineColor = Color.RGB(0x463E41), Anchor = UiAnchor.Middle }));
        AddChild(new ColorRect(new ColorRectConfig { X = centerX, Y = centerY, Width = PlusSize, Height = PlusThickness, Color = Color.RGB(BackgroundColor), Anchor = UiAnchor.Middle }));
        AddChild(new ColorRect(new ColorRectConfig { X = centerX, Y = centerY, Width = PlusThickness, Height = PlusSize, Color = Color.RGB(BackgroundColor), Anchor = UiAnchor.Middle }));

        AddChild(new SimpleText(new TextConfig { Text = $"{price}", X = RowWidth - 57, Y = centerY, FontSize = 24, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.MiddleRight }));
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE0), X = RowWidth - 55, Y = centerY, Width = 26, Height = 26, Anchor = UiAnchor.MiddleLeft }));
    }

    private static string GetOrdinal(int number) => number + (number / 10 % 10 == 1 ? "th" : (number % 10) switch {
        1 => "st",
        2 => "nd",
        3 => "rd",
        _ => "th"
    });
}