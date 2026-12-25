using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;

namespace AlloyClient.Game.Components.Hud.Inventory;

public static class ItemUse {

    public const byte AbilitySlot = 1;

    public static void Use(int objectId, byte slotId, Vector2 position, UseType useType = UseType.START_USE) {
        var packet = UseItem.CreatePacket();
        packet.Time = (int)Main.GetTime();
        packet.SlotObject.ObjectId = objectId;
        packet.SlotObject.SlotId = slotId;
        packet.ItemUsePos.X = position.X;
        packet.ItemUsePos.Y = position.Y;
        packet.UseType = (byte)useType;
        Client.QueuePacket(packet);
    }

    public static void UseHealthPotion(Player player) => UsePotion(player, Const.HealthPotionSlot, player.HealthStackCount, Const.HealthPotion);

    public static void UseMagicPotion(Player player) => UsePotion(player, Const.MagicPotionSlot, player.MagicStackCount, Const.MagicPotion);

    // The ones in the inventory are only used when the potion slot is empty
    private static void UsePotion(Player player, byte potionSlot, int count, ushort potionType) {
        if (count > 0) {
            Use(player.ObjectId, potionSlot, player.Position);
            return;
        }

        for (byte i = Const.EquipmentSlots; i < player.Equipment.Length; i++) {
            if (player.Equipment[i]?.ObjectType == potionType) {
                Use(player.ObjectId, i, player.Position);
                return;
            }
        }
    }
}
