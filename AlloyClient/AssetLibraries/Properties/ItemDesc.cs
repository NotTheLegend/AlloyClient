using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using AlloyClient.Game;

namespace AlloyClient.AssetLibraries.Properties;

public class ItemDesc {
    public readonly XElement Root;
    public readonly ushort ObjectType;
    public readonly string ObjectId;
    public readonly string Class;
    public readonly string DisplayId;
    public readonly string DisplayName;
    public readonly int Texture1;
    public readonly int Texture2;
    public readonly int Texture3;
    public readonly int SlotType;
    public readonly string Description;
    public readonly bool Consumable;
    public readonly bool InvUse;
    public readonly bool TypeOfConsumable;
    public readonly bool Soulbound;
    public readonly bool Potion;
    public readonly bool Usable;
    public readonly bool Resurrects;
    public readonly float RateOfFire;
    public readonly int Tier;
    public readonly int BagType;
    public readonly int FameBonus;
    public readonly int NumProjectiles;
    public readonly float ArcGap;
    public readonly int MpCost;
    public readonly float Cooldown;
    public readonly int Doses;
    public readonly int MaxDoses;
    public readonly string SuccessorId;
    public readonly bool Backpack;
    public readonly bool LDBoosted;
    public readonly bool LTBoosted;
    public readonly bool XpBoost;
    public readonly float Timer;
    public readonly int MpEndCost;
    public readonly bool MultiPhase; // does something else when the key is released
    public readonly int ManaCostPerSecond;
    public int MpToUse => MultiPhase ? MpEndCost : MpCost; // stars pay when the key is released
    public readonly bool PermaPet;
    public readonly int Quantity;
    public readonly int QuantityLimit;
    public readonly bool IsSetPiece;
    public readonly bool Treasure;
    public readonly bool PetFood;
    public readonly bool VaultItem;

    public readonly StatBoostDesc[] ActivateOnEquips;
    public readonly ActivateEffectDesc[] ActivateEffects;
    public readonly ActivateEffectDesc[] OnPlayerHitActivateEffects;
    public readonly ActivateEffectDesc[] OnPlayerShootActivateEffects;
    public readonly ActivateEffectDesc[] OnPlayerAbilityActivateEffects;
    public readonly ActivateEffectDesc[] OnPlayerPassiveActivateEffects;
    public readonly ActivateEffectDesc[] OnEnemyHitActivateEffects;
    public readonly ProjectileDesc Projectiles;
    public readonly ExtraInfoDesc[] ExtraInfo; // only for the tooltip

    public ItemDesc(ushort type, XElement xml) {
        Root = xml;
        ObjectType = type;
        ObjectId = xml.GetAttribute<string>("id");
        Class = xml.GetValue<string>("Class");
        DisplayId = xml.GetValue<string>("DisplayId");
        DisplayName = string.IsNullOrWhiteSpace(DisplayId) || DisplayId.StartsWith('{') ? ObjectId : DisplayId;
        Texture1 = xml.GetValue<int>("Tex1");
        Texture2 = xml.GetValue<int>("Tex2");
        Texture3 = xml.GetValue<int>("Tex3");
        SlotType = xml.GetValue<int>("SlotType");
        Description = CleanText(xml.GetValue<string>("Description", ""));
        Consumable = xml.HasElement("Consumable");
        Soulbound = xml.HasElement("Soulbound");
        Potion = xml.HasElement("Potion");
        Usable = xml.HasElement("Usable");
        Resurrects = xml.HasElement("Resurrects");
        RateOfFire = xml.GetValue<float>("RateOfFire", 1f);
        Tier = xml.GetValue<int>("Tier", -1);
        BagType = xml.GetValue<int>("BagType");
        FameBonus = xml.GetValue<int>("FameBonus");
        NumProjectiles = xml.GetValue<int>("NumProjectiles", 1);
        ArcGap = xml.GetValue<float>("ArcGap", 11.25f);
        MpCost = xml.GetValue<int>("MpCost");
        if (!xml.HasElement("MpCost") && xml.GetElement("Spell", out var spell)) { // some spells only have it in there
            MpCost = spell.GetValue<int>("MpCost");
        }
        ManaCostPerSecond = xml.GetValue<int>("MpCostPerSecond");
        MultiPhase = xml.HasElement("MultiPhase");
        Cooldown = xml.GetValue<float>("Cooldown", 0.5f);
        Doses = xml.GetValue<int>("Doses");
        MaxDoses = xml.GetValue<int>("MaxDoses");
        if (MaxDoses > 0) {
            Doses = Math.Max(Doses, 1);
        }
        SuccessorId = xml.GetValue<string>("SuccessorId");
        Backpack = xml.HasElement("Backpack");
        LDBoosted = xml.HasElement("LDBoosted");
        LTBoosted = xml.HasElement("LTBoosted");
        XpBoost = xml.HasElement("XpBoost");
        Timer = xml.GetValue<float>("Timer");
        MpEndCost = xml.GetValue<int>("MpEndCost", 0);
        InvUse = xml.HasElement("InvUse");
        TypeOfConsumable = InvUse || Consumable;
        IsSetPiece = xml.HasAttribute("setType");
        Treasure = xml.HasElement("Treasure");
        PetFood = xml.HasElement("PetFood");
        PermaPet = xml.HasElement("PermaPet");
        Quantity = xml.GetValue<int>("Quantity");
        QuantityLimit = xml.GetValue<int>("QuantityLimit");
        VaultItem = xml.HasElement("VaultItem");

        ActivateOnEquips = xml.Elements("ActivateOnEquip").Select(i => new StatBoostDesc(i)).ToArray();
        ActivateEffects = GetEffects(xml, "Activate");
        OnPlayerHitActivateEffects = GetEffects(xml, "OnPlayerHitActivate");
        OnPlayerShootActivateEffects = GetEffects(xml, "OnPlayerShootActivate");
        OnPlayerAbilityActivateEffects = GetEffects(xml, "OnPlayerAbilityActivate");
        OnPlayerPassiveActivateEffects = GetEffects(xml, "OnPlayerPassiveHitActivate");
        OnEnemyHitActivateEffects = GetEffects(xml, "OnEnemyHitActivate");
        Projectiles = xml.HasElement("Projectile") ? new ProjectileDesc(xml.Element("Projectile")) : null;
        ExtraInfo = xml.Elements("ExtraTooltipData").Elements("EffectInfo").Select(i => new ExtraInfoDesc(i)).ToArray();
    }

    /// <summary> Same as the server's, dropping an item on another one moves its doses instead of swapping them </summary>
    public bool CanStackOn(ItemDesc target) =>
        MaxDoses > 0 && target != null && target.ObjectType == ObjectType && target.MaxDoses == MaxDoses && target.Doses < target.MaxDoses;

    private static ActivateEffectDesc[] GetEffects(XElement xml, string name) => xml.Elements(name).Select(i => new ActivateEffectDesc(i)).ToArray();

    // Line breaks are written as \n, the real ones are only there to keep the XML readable
    public static string CleanText(string text) => Regex.Replace(text, @"\s+", " ").Replace(@"\n", "\n").Trim();
}

public class ExtraInfoDesc(XElement xml) {
    public readonly string Name = ItemDesc.CleanText(xml.GetAttribute<string>("name", ""));
    public readonly string Description = ItemDesc.CleanText(xml.GetAttribute<string>("description", ""));
}

public class StatBoostDesc(XElement xml) {
    public int Stat = xml.GetAttribute<int>("stat");
    public int Amount = xml.GetAttribute<int>("amount");
}

public class ProjectileDesc {

    public XElement Root { get; }
    
    public readonly int BulletType;
    public readonly string ObjectId;
    public readonly float Speed;
    public readonly int MinDamage;
    public readonly int MaxDamage;
    public readonly int LifetimeMS;
    public readonly ParticleTrailDesc Trail;
    public readonly bool MultiHit;
    public readonly bool PassesCover;
    public readonly bool Parametric;
    public readonly bool Boomerang;
    public readonly bool ArmorPiercing;
    public readonly bool Wavy;

    public readonly ConditionEffectDesc[] Effects;

    public readonly float Amplitude;
    public readonly float Frequency;
    public readonly float Magnitude;

    public ProjectileDesc(XElement xml) {
        Root = xml;
        BulletType = xml.GetAttribute<int>("id");
        ObjectId = xml.GetValue<string>("ObjectId");
        LifetimeMS = (int)xml.GetValue<float>("LifetimeMS");
        Speed = xml.GetValue<float>("Speed", 100);

        var dmg = xml.Element("Damage");
        if (dmg != null)
            MinDamage = MaxDamage = xml.GetValue<int>("Damage");
        else {
            MinDamage = xml.GetValue<int>("MinDamage");
            MaxDamage = xml.GetValue<int>("MaxDamage");
        }

        Effects = xml.Elements("ConditionEffect").Select(x => new ConditionEffectDesc(x.Value, x.GetAttribute<float>("duration"))).ToArray();
        
        Trail = xml.HasElement("ParticleTrail") ? new ParticleTrailDesc(xml.Element("ParticleTrail")) : null;

        MultiHit = xml.HasElement("MultiHit");
        PassesCover = xml.HasElement("PassesCover");
        ArmorPiercing = xml.HasElement("ArmorPiercing");
        Wavy = xml.HasElement("Wavy");
        Parametric = xml.HasElement("Parametric");
        Boomerang = xml.HasElement("Boomerang");

        Amplitude = xml.GetValue<float>("Amplitude", 0);
        Frequency = xml.GetValue<float>("Frequency", 1);
        Magnitude = xml.GetValue<float>("Magnitude", 3);
    }
}

public class ConditionEffectDesc {

    public int EffectId;
    public string EffectName;
    public int DurationMS;
    public float Range;
    
    public ConditionEffectDesc(string eff, float duration, float range = 0f) {
        EffectName = eff;
        EffectId = ConditionEffect.ValueFromName(eff);
        if (duration < 100) { // nah, this is crazy
            duration *= 1000;
        }
        DurationMS = (int)duration;
        Range = range;
    }
}

public class ParticleTrailDesc {

    public uint Color;
    public int LifetimeMS;
    public int Size;

    public ParticleTrailDesc(XElement xml) {
        Color = string.IsNullOrEmpty(xml.Value) ? 0 : Convert.ToUInt32(xml.Value, 16);
        LifetimeMS = xml.GetAttribute<int>("lifetimeMS");
        Size = xml.GetAttribute<int>("size");
    }
}

public class ActivateEffectDesc {
    public readonly string Effect;
    public readonly ConditionEffect ConditionEffect;
    public readonly ConditionEffect CheckExistingEffect;

    public readonly int TotalDamage;
    public readonly float Radius;
    public readonly float EffectDuration;
    public readonly float DurationSec;
    public readonly int DurationMS;
    public readonly int Amount;
    public readonly float Range;
    public readonly float MaximumDistance;
    public readonly string ObjectId;
    public readonly string Id;
    public readonly int MaxTargets;
    public readonly uint? Color;
    public readonly int Stats;
    public readonly float Cooldown;
    public readonly bool RemoveSelf;
    public readonly string DungeonName;
    public readonly string LockedName;
    public readonly int ThrowTimeMS;
    public readonly string ConditionName; // null when it doesn't have one
    public readonly string ExistingConditionName;
    public readonly bool UseWisMod;
    public readonly int ImpactDamage;
    public readonly int NumShots;
    public readonly string Target;
    public readonly string Center;
    public readonly bool IgnoreOnTooltip;

    // What the effects that activate by themselves need to do it
    public readonly float Proc;
    public readonly int HealthThreshold;
    public readonly int HealthRequired;
    public readonly float HealthRequiredRelative;
    public readonly int ManaCost;
    public readonly int ManaRequired;
    public readonly int DamageThreshold;
    public readonly string RequiredConditions;

    public ActivateEffectDesc(XElement xml) {
        Effect = xml.Value.Trim();

        if (xml.HasAttribute("effect"))
            Enum.TryParse(xml.GetAttribute<string>("effect"), out ConditionEffect);

        if (xml.HasAttribute("condEffect"))
            Enum.TryParse(xml.GetAttribute<string>("condEffect"), out ConditionEffect);

        if (xml.HasAttribute("checkExistingEffect"))
            Enum.TryParse(xml.GetAttribute<string>("checkExistingEffect"), out CheckExistingEffect);

        if (xml.HasAttribute("color")) {
            Color = xml.GetAttribute<string>("color") == "-1" ? 0xFFFFFF : xml.GetAttribute<uint>("color"); // -1 is white
        }

        TotalDamage = xml.GetAttribute<int>("totalDamage");
        Radius = xml.GetAttribute<float>("radius");
        EffectDuration = xml.GetAttribute<float>("condDuration");
        DurationSec = xml.GetAttribute<float>("duration");
        DurationMS = (int) (DurationSec * 1000.0f);
        Amount = xml.GetAttribute<int>("amount");
        Range = xml.GetAttribute<float>("range");
        ObjectId = xml.GetAttribute<string>("objectId");
        Id = xml.GetAttribute<string>("id");
        MaximumDistance = xml.GetAttribute<float>("maxDistance");
        MaxTargets = xml.GetAttribute<int>("maxTargets");
        Stats = xml.GetAttribute<int>("stat");
        Cooldown = xml.GetAttribute<float>("cooldown");
        RemoveSelf = xml.GetAttribute<bool>("removeSelf");
        DungeonName = xml.GetAttribute<string>("dungeonName");
        LockedName = xml.GetAttribute<string>("lockedName");
        ThrowTimeMS = (int) (xml.GetAttribute("throwTime", 1.5f) * 1000.0f);
        ConditionName = GetConditionName(xml, "condEffect") ?? GetConditionName(xml, "effect");
        ExistingConditionName = GetConditionName(xml, "checkExistingEffect");
        UseWisMod = xml.GetAttribute<bool>("useWisMod");
        ImpactDamage = xml.GetAttribute<int>("impactDamage");
        NumShots = xml.GetAttribute<int>("numShots");
        Target = xml.GetAttribute<string>("target");
        Center = xml.GetAttribute<string>("center");
        IgnoreOnTooltip = xml.GetAttribute<bool>("ignoreOnTooltip");
        Proc = xml.GetAttribute<float>("proc");
        HealthThreshold = (int)xml.GetAttribute<float>("hpMinThreshold");
        HealthRequired = (int)xml.GetAttribute<float>("hpRequired");
        HealthRequiredRelative = xml.GetAttribute<float>("hpRequiredRelative");
        ManaCost = (int)xml.GetAttribute<float>("manaCost");
        ManaRequired = (int)xml.GetAttribute<float>("manaRequired");
        DamageThreshold = (int)xml.GetAttribute<float>("damageThreshold");
        RequiredConditions = xml.GetAttribute<string>("requiredConditions");
    }

    private static string GetConditionName(XElement xml, string attribute) {
        var name = xml.GetAttribute<string>(attribute);
        return string.IsNullOrWhiteSpace(name) || name == "Nothing" ? null : name;
    }
}