using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui;

namespace AlloyClient.Game.Components.Hud.Inventory;

public static class ItemUse {

    public const byte AbilitySlot = 1;

    private const double ReservedTime = 1000;

    // When something was sent to each slot. They look empty until the server answers, but a second item would swap the first one back
    private static readonly double[] ReservedAt = new double[Const.EquipmentSlots + Const.InventorySlots * 2];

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

    public static void Swap(Entity from, byte fromSlot, Entity to, byte toSlot) {
        var swap = InvSwap.CreatePacket();
        swap.SlotObj1 = new ObjectSlot { ObjectId = from.ObjectId, SlotId = fromSlot };
        swap.SlotObj2 = new ObjectSlot { ObjectId = to.ObjectId, SlotId = toSlot };
        Client.QueuePacket(swap);
    }

    /// <summary>
    /// Takes an item from a bag or chest. Potions go to their own slots first, and with a full inventory equipment gets swapped with what the player has on
    /// </summary>
    /// <param name="takeOnly"> Nothing can be left in the container </param>
    /// <param name="left"> What's in the container's slot after it </param>
    /// <returns> Whether there was somewhere to put it </returns>
    public static bool Take(Player player, Entity container, byte slotId, bool takeOnly, out ItemDesc left) {
        left = null;
        var item = container.Equipment[slotId];
        if (item == null) {
            return false;
        }

        if (GetPotionSlot(player, item) is { } potionSlot) {
            Swap(container, slotId, player, potionSlot);
            return true;
        }

        var stackSlot = FindStack(player, item);
        if (stackSlot >= 0) {
            left = item; // the server says how many doses didn't fit
            Swap(container, slotId, player, (byte)stackSlot);
            return true;
        }

        if (!IsInventoryFull(player)) {
            var free = FindEmptySlot(player, true);
            if (free < 0) {
                return false; // the last ones are waiting for other items
            }

            ReservedAt[free] = Main.GameTime.TotalMs;
            Swap(container, slotId, player, (byte)free);
            return true;
        }

        var equipmentSlot = GetEquipmentSlot(player, item);
        if (equipmentSlot < 0 || takeOnly && player.Equipment[equipmentSlot] != null) {
            return false;
        }

        left = player.Equipment[equipmentSlot];
        Swap(container, slotId, player, (byte)equipmentSlot);
        return true;
    }

    public static bool IsInventoryFull(Player player) => FindEmptySlot(player, false) < 0;

    private static int FindEmptySlot(Player player, bool skipReserved) {
        var end = Const.EquipmentSlots + Const.InventorySlots * (player.HasBackPack ? 2 : 1);
        for (int i = Const.EquipmentSlots; i < end; i++) {
            var isReserved = ReservedAt[i] > 0 && Main.GameTime.TotalMs - ReservedAt[i] < ReservedTime;
            if (player.Equipment[i] == null && !(skipReserved && isReserved)) {
                return i;
            }
        }

        return -1;
    }

    private static int FindStack(Player player, ItemDesc item) {
        var end = Const.EquipmentSlots + Const.InventorySlots * (player.HasBackPack ? 2 : 1);
        for (int i = Const.EquipmentSlots; i < end; i++) {
            if (item.CanStackOn(player.Equipment[i])) {
                return i;
            }
        }

        return -1;
    }

    // Null when it isn't a potion, or when no more fit
    private static byte? GetPotionSlot(Player player, ItemDesc item) => item.Doses > 1 ? null : item.ObjectType switch {
        Const.HealthPotion when player.HealthStackCount < Const.MaxPotions => Const.HealthPotionSlot,
        Const.MagicPotion when player.MagicStackCount < Const.MaxPotions => Const.MagicPotionSlot,
        _ => null
    };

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

    public static bool IsUsableBy(Player player, ItemDesc item) => item.SlotType == ItemConstants.PotionType || player.Properties.SlotTypes.Contains(item.SlotType);

    /// <summary> Returns -1 when the player can't equip it </summary>
    public static int GetEquipmentSlot(Player player, ItemDesc item) {
        var slotTypes = player.Properties.SlotTypes;
        for (var i = 0; i < Const.EquipmentSlots && i < slotTypes.Count; i++) {
            if (slotTypes[i] == item.SlotType) {
                return i;
            }
        }

        return -1;
    }
}
