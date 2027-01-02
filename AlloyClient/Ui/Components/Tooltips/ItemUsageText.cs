using System.Collections.Generic;
using System.Linq;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;
using KeyNames = AlloyClient.Ui.Options.Components.KeyNames;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> The last part of an item's tooltip, with who can use it and how </summary>
public static class ItemUsageText {

    private const uint TextColor = 0xB3B3B3;
    private const uint HintColor = 0xFFFFFF;
    private const uint WarningColor = 0xFC8642;

    private const string VaultChest = "Vault Chest";

    /// <param name="player"> The local player, null when the item isn't compared with them </param>
    /// <param name="owner"> Who has the item, null when it's only being shown </param>
    public static string Create(ItemDesc item, Player player, Entity owner, int slotId) {
        var lines = new List<string>();
        if (item.VaultItem && owner != null && owner.Properties.ObjectId != VaultChest) {
            lines.Add(TooltipMarkup.Colored("Store this item in your Vault to avoid losing it!", WarningColor, true));
        }

        if (item.Soulbound) {
            lines.Add(TooltipMarkup.Colored("Soulbound", TextColor));
        }

        if (player != null) {
            if (ItemUse.IsUsableBy(player, item)) {
                AddInstructions(lines, item, player, owner, slotId);
            } else {
                lines.Add(TooltipMarkup.Colored($"Not usable by {player.Properties.DisplayName}", WarningColor, true));
            }
        }

        var classes = GetClasses(item);
        if (classes.Length > 0) {
            lines.Add(TooltipMarkup.Colored($"Usable by: {string.Join(", ", classes)}", TextColor));
        }

        return string.Join('\n', lines);
    }

    private static void AddInstructions(List<string> lines, ItemDesc item, Player player, Entity owner, int slotId) {
        var isMine = owner == player;
        if (item.Consumable) {
            lines.Add(TooltipMarkup.Colored("Consumed with use", TextColor));
            AddHint(isMine ? "Double-Click or Shift-Click to use" : "Double-Click to take & Shift-Click to use");
        } else if (item.InvUse) {
            lines.Add(TooltipMarkup.Colored("Can be used multiple times", TextColor));
            AddHint(isMine ? "Shift-Click to use" : "Double-Click to take & Shift-Click to use");
        } else if (ItemUse.GetEquipmentSlot(player, item) >= 0) {
            if (item.Usable) {
                lines.Add(TooltipMarkup.Colored($"Press [{KeyNames.Get(Settings.Special.Key)}] in world to use", HintColor));
            }

            lines.Add(TooltipMarkup.Colored("Must be equipped to use", TextColor));
            if (!isMine) {
                AddHint(ItemUse.IsInventoryFull(player) ? "Double-Click to equip" : "Double-Click to take");
            } else if (slotId >= Const.EquipmentSlots) {
                AddHint("Double-Click to equip");
            }
        }

        return;

        void AddHint(string text) {
            if (owner != null) {
                lines.Add(TooltipMarkup.Colored(text, HintColor));
            }
        }
    }

    // Everyone can use potions and rings
    private static string[] GetClasses(ItemDesc item) {
        if (item.SlotType is ItemConstants.AllType or ItemConstants.PotionType or ItemConstants.RingType) {
            return [];
        }

        return ObjectLibrary.TypeToClassProps.Keys.Order()
            .Select(type => ObjectLibrary.TypeToObjectProps[type])
            .Where(properties => properties.SlotTypes.Contains(item.SlotType))
            .Select(properties => properties.DisplayName)
            .ToArray();
    }
}
