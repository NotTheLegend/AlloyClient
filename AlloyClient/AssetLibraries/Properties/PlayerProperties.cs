using System.Linq;
using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;

public class PlayerProperties {
    public readonly int Hp;
    public readonly int MaxHp;
    
    public readonly int Mp;
    public readonly int MaxMp;
    
    public readonly int Attack;
    public readonly int MaxAttack;
    
    public readonly int Defense;
    public readonly int MaxDefense;
    
    public readonly int Speed;
    public readonly int MaxSpeed;
    
    public readonly int Dexterity;
    public readonly int MaxDexterity;
    
    public readonly int Vitality;
    public readonly int MaxVitality;
    
    public readonly int Wisdom;
    public readonly int MaxWisdom;

    public readonly UnlockLevel[] UnlockLevels;
    public readonly int UnlockCost;

    public PlayerProperties(XElement xml) {
        Hp = xml.GetValue<int>("MaxHitPoints");
        var maxHitPointsElement = xml.Element("MaxHitPoints");
        MaxHp = maxHitPointsElement.GetAttribute<int>("max");
        
        Mp = xml.GetValue<int>("MaxMagicPoints");
        var maxMagicPointsElement = xml.Element("MaxMagicPoints");
        MaxMp = maxMagicPointsElement.GetAttribute<int>("max");
        
        Attack = xml.GetValue<int>("Attack");
        var attackElement = xml.Element("Attack");
        MaxAttack = attackElement.GetAttribute<int>("max");
        
        Defense = xml.GetValue<int>("Defense");
        var defenseElement = xml.Element("Defense");
        MaxDefense = defenseElement.GetAttribute<int>("max");
        
        Speed = xml.GetValue<int>("Speed");
        var speedElement = xml.Element("Speed");
        MaxSpeed = speedElement.GetAttribute<int>("max");
        
        Dexterity = xml.GetValue<int>("Dexterity");
        var dexterityElement = xml.Element("Dexterity");
        MaxDexterity = dexterityElement.GetAttribute<int>("max");
        
        Vitality = xml.GetValue<int>("HpRegen");
        var hpRegenElement = xml.Element("HpRegen");
        MaxVitality = hpRegenElement.GetAttribute<int>("max");
        
        Wisdom = xml.GetValue<int>("MpRegen");
        var mpRegenElement = xml.Element("MpRegen");
        MaxWisdom = mpRegenElement.GetAttribute<int>("max");

        UnlockLevels = xml.Elements("UnlockLevel").Select(level => new UnlockLevel(level)).ToArray();
        UnlockCost = xml.GetValue<int>("UnlockCost");
    }
    
}

public class UnlockLevel(XElement xml) {
    public readonly ushort ClassType = xml.GetAttribute<ushort>("type");
    public readonly int Level = xml.GetAttribute<int>("level");
}