namespace AlloyClient;

public static class Const {
    public const ushort DefaultTile = 0xFF;
    public const ushort CompositeTile = 0xFD;
    public const ushort DefaultClass = 0x030E; // wizard
    public const ushort HealthPotion = 0x0A22; // the item in the hp slot
    public const ushort MagicPotion = 0x0A23; // the item in the mp slot
    public const byte HealthPotionSlot = 255; // slot ids of the hp and mp slot
    public const byte MagicPotionSlot = 254;
    public const ushort VaultChest = 0x0504; // what you get for buying a closed one
    public const string NexusName = "Nexus"; // names of the worlds in MapInfo
    public const string VaultName = "Vault";
    public const string ClothBazaarName = "Cloth Bazaar";
    public const string GuildHallName = "Guild Hall";
    public const string DavyJonesName = "DavyJones";
    public const int MaxPotions = 6; // how many fit in the hp and mp slot
    public const int MaxLevel = 20; // no more xp from here on, only fame
    public const int EquipmentSlots = 4; // the inventory slots start after them
    public const int InventorySlots = 8; // also how many the backpack has
    public const int StatPotionGain = 5; // max hp/mp from one potion of life/mana
}