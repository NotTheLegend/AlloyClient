using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> An item next to the one that the player has in the same slot. Decides the color of each value in the tooltip </summary>
public sealed class ItemComparison {

    private const int MinScalingWisdom = 50;

    public readonly ItemDesc Item;
    public readonly ItemDesc Equipped; // null when the slot is empty, or when the player can't equip the item
    public readonly bool CanEquip;

    private readonly int _wisdom;

    public ItemComparison(ItemDesc item, Player player) {
        Item = item;
        if (player == null) {
            return;
        }

        var slot = ItemUse.GetEquipmentSlot(player, item);
        CanEquip = slot >= 0;
        Equipped = CanEquip ? player.Equipment[slot] : null;
        _wisdom = player.Wisdom;
    }

    /// <summary> For what the equipped item doesn't have at all </summary>
    public uint NewColor => CanEquip ? TooltipMarkup.BetterColor : TooltipMarkup.NeutralColor;

    public uint GetColor(float value, float? equipped, bool lowerIsBetter = false) {
        if (!CanEquip || equipped == null) {
            return NewColor;
        }

        var difference = lowerIsBetter ? equipped.Value - value : value - equipped.Value;
        return difference switch {
            > 0 => TooltipMarkup.BetterColor,
            < 0 => TooltipMarkup.WorseColor,
            _ => TooltipMarkup.NeutralColor
        };
    }

    public string Number(float value, float? equipped, bool lowerIsBetter = false, string suffix = "")
        => TooltipMarkup.Colored(TooltipMarkup.Format(value) + suffix, GetColor(value, equipped, lowerIsBetter));

    /// <summary> Same as the server's AbilityHelpers.UseWisMod </summary>
    public float ApplyWisMod(float value, int decimals) {
        if (_wisdom < MinScalingWisdom) {
            return value;
        }

        var precision = Math.Pow(10, decimals);
        return (float)(Math.Truncate((value + (double)value * _wisdom / 150) * precision) / precision);
    }
}
