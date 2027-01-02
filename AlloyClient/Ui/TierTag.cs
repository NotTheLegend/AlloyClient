using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Ui;

/// <summary> T0-T15 for tiered items, ST for the ones that are part of a set, UT for the rest </summary>
public static class TierTag {

    public static bool IsShownFor(ItemDesc item) => item is { Consumable: false, Treasure: false, PetFood: false } && item.SlotType != ItemConstants.PotionType;

    public static (string Text, uint Color) Get(ItemDesc item) {
        if (item.Tier != -1) {
            return ($"T{item.Tier}", 0xFFFFFFu);
        }

        return item.IsSetPiece ? ("ST", 0xFF9900u) : ("UT", 0x8A2BE2u);
    }
}
