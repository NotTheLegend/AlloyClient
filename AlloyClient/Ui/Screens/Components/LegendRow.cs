using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class LegendRow : Sprite {

    public const int RowWidth = 1008;
    public const int RowHeight = 75;

    private const int TextY = 25; // no anchors, they would move the texts up or down
    private const int PlaceX = 109;
    private const int IconX = 142;
    private const int IconSize = 74;
    private const int NameX = 227;
    private const int EquipmentX = 533;
    private const int EquipmentSlots = 4;
    private const int FameX = 880;
    private const int FameIconSize = 28;

    private const uint OwnColor = 0xFCC219;
    private const uint FirstColor = 0xFDFF8F;

    private readonly ColorRect _background;
    private int _over; // the mouse gets to the next child before it leaves the last one

    public LegendRow(Legend legend, int place) {
        TabEnabled = true;
        _background = AddChild(new ColorRect(new ColorRectConfig { Width = RowWidth, Height = RowHeight, Color = Color.Black, Alpha = 0 }));

        var isOwn = GlobalData.TryGet<AccountData>(out var account) && account.AccountId == legend.AccountId;
        var color = isOwn ? OwnColor : place == 1 ? FirstColor : 0xFFFFFF;
        AlignRight(AddText($"{place}.", PlaceX, color));
        AddChild(new CharacterIcon(legend.Character, IconX, (RowHeight - IconSize) / 2 - 2, IconSize));
        AddText(legend.Name, NameX, color);

        var items = Enumerable.Range(0, EquipmentSlots).Select(slot => ObjectLibrary.TypeToItem.GetValueOrDefault((ushort)legend.Character.Equipment.ElementAtOrDefault(slot))).ToArray();
        var equipment = AddChild(new EquippedGrid(items, ObjectLibrary.TypeToObjectProps[legend.Character.ObjectType].SlotTypes));
        equipment.X = EquipmentX;
        equipment.Y = (RowHeight - equipment.Height) / 2;

        AlignRight(AddText($"{legend.TotalFame}", FameX, color));
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE0), X = FameX + 2, Y = (RowHeight - FameIconSize) / 2, Width = FameIconSize, Height = FameIconSize }));

        AddEventListener(MouseEvent.MouseOver, () => ChangeOver(1));
        AddEventListener(MouseEvent.MouseOut, () => ChangeOver(-1));
    }

    private SimpleText AddText(string text, int x, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = TextY, FontSize = 29, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));

    private static void AlignRight(SimpleText text) => text.X -= (int)text.TextWidth;

    private void ChangeOver(int change) {
        _over += change;
        _background.Alpha = _over > 0 ? 0.4f : 0;
    }
}
