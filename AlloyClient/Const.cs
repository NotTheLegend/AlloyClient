namespace AlloyClient;

public static class Const {
    public const ushort DefaultTile = 0xFF;
    public const ushort CompositeTile = 0xFD;
    public const ushort DefaultClass = 0x030E; // wizard
    public const ushort HealthPotion = 0x0A22; // the item in the hp slot
    public const ushort MagicPotion = 0x0A23; // the item in the mp slot
    public const ushort VaultChest = 0x0504; // what you get for buying a closed one
    public const int MaxPotions = 6; // how many fit in the hp and mp slot
    public const int MaxLevel = 20; // no more xp from here on, only fame
    public const int StatPotionGain = 5; // max hp/mp from one potion of life/mana
}