using System.Linq;
using System.Xml.Linq;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Data;

public sealed class CharacterListData(XElement xml) : IGlobalData {

    public readonly int NextCharId = xml.GetAttribute("nextCharId", 0);

    public readonly int MaxNumChars = xml.GetAttribute("maxNumChars", 0);

    public readonly int CharSlotCost = xml.GetAttribute("charSlotCost", 0);

    public readonly int[] OwnedSkins = xml.GetValue("OwnedSkins", "").FromCommaSepString(",");

    public readonly string[] UnlockedClasses = xml.Elements("ClassAvailabilityList").Elements("ClassAvailability").Where(c => c.Value == "unrestricted").Select(c => c.GetAttribute<string>("id")).ToArray(); // bought or already played

    public readonly SavedCharacter[] Characters = xml.Elements("Char").Select(c => new SavedCharacter(c)).ToArray();
}

public sealed class SavedCharacter(XElement xml) {

    public readonly int Id = xml.GetAttribute("id", 0);

    public readonly ushort ObjectType = xml.GetValue<ushort>("ObjectType");

    public readonly ushort SkinType = xml.GetValue<ushort>("Texture"); // 0 = classic

    public readonly int Dye1 = xml.GetValue("Tex1", 0);

    public readonly int Dye2 = xml.GetValue("Tex2", 0);
    
    public readonly int Dye3 = xml.GetValue("Tex3", 0);

    public readonly int Level = xml.GetValue("Level", 0);

    public readonly int Experience = xml.GetValue("Experience", 0);

    public readonly int CurrentFame = xml.GetValue("CurrentFame", 0);

    private readonly int[] _itemTypes = xml.GetValue("Equipment", "").FromCommaSepString(",");

    private readonly byte[] _itemData = xml.GetValue("ItemDatas", "").FromCommaSepString(",").Select(value => (byte)value).ToArray();

    private ItemDesc[] _items; // characters can be loaded before the items are

    /// <summary> With everything that makes them different from the others of their type. Empty slots are null </summary>
    public ItemDesc[] Items => _items ??= ItemData.ApplyAll(_itemTypes, _itemData);

    public readonly bool HasBackpack = xml.GetValue("HasBackpack", "") is "1" or "true";

    public readonly int MaxHitPoints = xml.GetValue("MaxHitPoints", 0);

    public readonly int HitPoints = xml.GetValue("HitPoints", 0);

    public readonly int MaxMagicPoints = xml.GetValue("MaxMagicPoints", 0);

    public readonly int MagicPoints = xml.GetValue("MagicPoints", 0);

    public readonly int Attack = xml.GetValue("Attack", 0);

    public readonly int Defense = xml.GetValue("Defense", 0);

    public readonly int Speed = xml.GetValue("Speed", 0);

    public readonly int Dexterity = xml.GetValue("Dexterity", 0);

    public readonly int Vitality = xml.GetValue("Vitality", 0);

    public readonly int Wisdom = xml.GetValue("Wisdom", 0);
}