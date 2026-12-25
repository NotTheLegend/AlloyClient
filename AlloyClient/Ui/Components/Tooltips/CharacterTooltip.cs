using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Screens.Components;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class CharacterTooltip : Tooltip {

    private const int Margin = 10;
    private const int BarHeight = 22;
    private const int EquipmentSlots = 4;
    private const int InventorySlots = 8;
    private const int BackpackStart = EquipmentSlots + InventorySlots;

    private int _y = Margin;

    public CharacterTooltip(SavedCharacter character) : base(0, 0) {
        var properties = ObjectLibrary.TypeToObjectProps[character.ObjectType];
        var background = AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 4));

        AddChild(new CharacterIcon(character, Margin, _y, 40));
        var name = AddText(GlobalData.Get<AccountData>()?.Name ?? "", 18, FontType.Bold, 0xB3B3B3);
        name.X += 46;
        name.Y += 9;
        var info = AddText($"({properties.DisplayName} {character.Level})", 16, FontType.Normal, 0xB3B3B3);
        info.X = name.X + name.Width + 5;
        info.Y = name.Y + 1;
        _y += 46;

        AddBar("HP", 14693428, character.HitPoints, character.MaxHitPoints);
        AddBar("MP", 6325472, character.MagicPoints, character.MaxMagicPoints);
        _y += 4;

        var items = Enumerable.Range(0, BackpackStart + InventorySlots)
            .Select(slot => ObjectLibrary.TypeToItem.GetValueOrDefault((ushort)character.Equipment.ElementAtOrDefault(slot))).ToArray();
        AddNext(new EquippedGrid(items[..EquipmentSlots], properties.SlotTypes), 6);
        AddNext(new InventoryGrid(items[EquipmentSlots..BackpackStart]), 6).X += 4;
        var backpack = items[BackpackStart..];
        if (character.HasBackpack || backpack.Any(item => item != null)) { // not every server sends HasBackpack
            AddNext(new InventoryGrid(backpack), 6).X += 4;
        }
        _y += 4;

        var divider = AddNext(new ColorRect(new ColorRectConfig { Width = EquippedGrid.GridWidth, Height = 2, Color = Color.RGB(0x1C1C1C) }), 8);

        var fame = ClassUtils.GetBestFame(character.ObjectType);
        AddNext(AddText($"{FameUtils.FameToStar(fame)} of {FameUtils.StarFameRequirements.Length} Class Quests Completed\nBest Level Achieved: {ClassUtils.GetBestLevel(character.ObjectType)}\nBest Fame Achieved: {fame}", 16, FontType.Normal, 0x5EB531), 4);

        var nextFame = FameUtils.NextStarFame(fame, 0);
        if (nextFame > 0) {
            AddNext(AddText($"Next Goal: Earn {nextFame} Fame\n  with a {properties.DisplayName}", 15, FontType.Normal, 0xFC8642), 4);
        }

        var width = Math.Max(EquippedGrid.GridWidth, info.X + info.Width - Margin);
        divider.Resize(width, 2);
        background.Resize(width + Margin * 2, _y + Margin - 4);
    }

    private void AddBar(string label, uint color, int value, int max) => AddNext(new StatusBar(EquippedGrid.GridWidth, BarHeight, color, 0x545454, 0xFFFFFF, label), 4).Update(value, max);

    private SimpleText AddText(string text, int fontSize, FontType fontType, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = Margin, Y = _y, FontSize = fontSize, FontType = fontType, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 2)
    }));

    private T AddNext<T>(T child, int gap) where T : DisplayObject {
        child.X = Margin;
        child.Y = _y;
        _y += child.Height + gap;
        return AddChild(child);
    }
}