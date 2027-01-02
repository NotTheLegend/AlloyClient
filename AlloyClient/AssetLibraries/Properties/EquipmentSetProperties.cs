using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;

/// <summary> Items that give more stats when they're equipped together. The server is who adds them </summary>
public sealed class EquipmentSetProperties {

    private static readonly (string Element, int Pieces)[] BonusElements = [("ActivateOnEquip2", 2), ("ActivateOnEquip3", 3), ("ActivateOnEquipAll", Const.EquipmentSlots)];

    public readonly string Name;
    public readonly (int Slot, ushort ItemType)[] Pieces; // there can be more than one for the same slot
    public readonly (int Pieces, int StatId, int Amount)[] Bonuses; // each one also has the ones before it

    public EquipmentSetProperties(XElement xml) {
        Name = xml.GetAttribute<string>("id");
        Pieces = xml.Elements("Setpiece").Where(p => p.Value.Trim() == "Equipment")
            .Select(p => (p.GetAttribute<int>("slot"), p.GetAttribute<ushort>("itemtype"))).ToArray();

        var bonuses = new List<(int, int, int)>();
        foreach (var (element, pieces) in BonusElements) {
            bonuses.AddRange(xml.Elements(element).Where(b => b.Value.Trim() == "IncrementStat")
                .Select(b => (pieces, b.GetAttribute<int>("stat"), b.GetAttribute<int>("amount"))));
        }

        Bonuses = bonuses.ToArray();
    }

    public int CountEquipped(ItemDesc[] equipment) {
        var count = 0;
        for (var slot = 0; slot < Const.EquipmentSlots; slot++) {
            if (equipment[slot] != null && Pieces.Contains((slot, equipment[slot].ObjectType))) {
                count++;
            }
        }

        return count;
    }
}
