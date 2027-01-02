using System.Linq;
using System.Text;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Util;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> The sets that an item is part of. The bonuses that our player already has are brighter </summary>
public static class ItemSetText {

    private const uint SetColor = 0xFF9900;
    private const uint InactiveSetColor = 0x684E28;
    private const uint InactiveStatColor = 0x75754B;

    /// <param name="player"> Null when it's only being shown </param>
    /// <returns> Empty if it isn't in any </returns>
    public static string Create(ItemDesc item, Player player) {
        var text = new StringBuilder();
        foreach (var set in EquipmentSetLibrary.Sets) {
            if (set.Bonuses.Length == 0 || !set.Pieces.Any(p => p.ItemType == item.ObjectType)) {
                continue;
            }

            Append(text, TooltipMarkup.Colored(set.Name, SetColor, true));
            var equipped = player == null ? 0 : set.CountEquipped(player.Equipment);
            foreach (var bonuses in set.Bonuses.GroupBy(b => b.Pieces)) {
                var isActive = equipped >= bonuses.Key;
                Append(text, TooltipMarkup.Colored(bonuses.Key == Const.EquipmentSlots ? "Full Set" : $"{bonuses.Key} Pieces", isActive ? SetColor : InactiveSetColor));
                foreach (var (_, statId, amount) in bonuses) {
                    if (StatsUtil.FromId(statId) is { } stat) {
                        Append(text, TooltipMarkup.Colored($"{TooltipMarkup.FormatSigned(amount)} {stat}", isActive ? TooltipMarkup.NeutralColor : InactiveStatColor));
                    }
                }
            }
        }

        return text.ToString();
    }

    private static void Append(StringBuilder text, string line) {
        if (text.Length > 0) {
            text.Append('\n');
        }

        text.Append(line);
    }
}
