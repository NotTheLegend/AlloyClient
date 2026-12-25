using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using AlloyClient.Logging;
using AlloyClient.Networking;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Assets.XmlStructs;

/// <summary>
/// What makes an item different from the others of its type. The server sends it as a list of bytes separated by commas:
/// how many fields changed, followed by the id and the value of each one
/// </summary>
public static class ItemData {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(ItemData));

    private enum FieldType {
        Flag, // the element is there or it isn't
        Short,
        Int,
        Float,
        Text
    }

    // XML element of each field, in the same order as the server's ItemField. The ones after these are lists (activate effects,
    // stat boosts and projectiles), which never change
    private static readonly (string Element, FieldType Type)[] Fields = [
        (null, FieldType.Short), // ObjectType, it has its own stat
        ("@id", FieldType.Text),
        ("Class", FieldType.Text),
        ("DisplayId", FieldType.Text),
        ("Tex1", FieldType.Int),
        ("Tex2", FieldType.Int),
        ("SlotType", FieldType.Int),
        ("Description", FieldType.Text),
        ("Consumable", FieldType.Flag),
        ("InvUse", FieldType.Flag),
        ("Soulbound", FieldType.Flag),
        ("Potion", FieldType.Flag),
        ("Usable", FieldType.Flag),
        ("Resurrects", FieldType.Flag),
        ("RateOfFire", FieldType.Float),
        ("Tier", FieldType.Int),
        ("BagType", FieldType.Int),
        ("FameBonus", FieldType.Int),
        ("NumProjectiles", FieldType.Int),
        ("ArcGap", FieldType.Float),
        ("MpCost", FieldType.Int),
        ("MpEndCost", FieldType.Int),
        ("MpCostPerSecond", FieldType.Int),
        ("Cooldown", FieldType.Float),
        ("Doses", FieldType.Int),
        ("MaxDoses", FieldType.Int),
        ("SuccessorId", FieldType.Text),
        ("Backpack", FieldType.Flag),
        ("LDBoosted", FieldType.Flag),
        ("LTBoosted", FieldType.Flag),
        ("XpBoost", FieldType.Flag),
        ("Timer", FieldType.Float),
        ("MultiPhase", FieldType.Flag),
        ("Treasure", FieldType.Flag),
        ("PermaPet", FieldType.Flag),
        ("Quantity", FieldType.Int),
        ("QuantityLimit", FieldType.Int)
    ];

    /// <summary> Returns the same item when there's nothing different about it </summary>
    public static ItemDesc Apply(ItemDesc item, string data) {
        if (string.IsNullOrEmpty(data) || data == "0") {
            return item;
        }

        try {
            var xml = new XElement(item.Root);
            ReadFields(xml, data);
            return new ItemDesc(item.ObjectType, xml);
        } catch (Exception e) {
            Logger.Log(LogLevel.Error, $"Invalid data for {item.ObjectId}: {data}. {e.Message}");
            return item;
        }
    }

    private static void ReadFields(XElement xml, string data) {
        var reader = new SpanReader(data.Split(',').Select(byte.Parse).ToArray());
        var count = reader.ReadByte();
        for (var i = 0; i < count; i++) {
            var id = reader.ReadByte();
            if (id >= Fields.Length) { // no way to know where the next one starts
                Logger.Log(LogLevel.Warning, $"Unsupported item data field: {id}");
                return;
            }

            var (element, type) = Fields[id];
            var value = ReadValue(ref reader, type);
            if (element == "@id") {
                xml.SetAttributeValue("id", value);
            } else if (element != null) {
                xml.SetElementValue(element, value); // null removes it
            }
        }
    }

    private static string ReadValue(ref SpanReader reader, FieldType type) {
        switch (type) {
            case FieldType.Flag:
                return reader.ReadBoolean() ? "" : null;
            case FieldType.Short:
                return reader.ReadUInt16().ToString();
            case FieldType.Int:
                return reader.ReadInt32().ToString(CultureInfo.InvariantCulture);
            case FieldType.Float:
                return reader.ReadSingle().ToString(CultureInfo.InvariantCulture);
            case FieldType.Text:
                return reader.ReadUTF();
            default:
                throw new ArgumentOutOfRangeException(nameof(type));
        }
    }
}
