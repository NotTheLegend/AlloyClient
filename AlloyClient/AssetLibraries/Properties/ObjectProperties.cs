using System.Collections.Generic;
using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;


public class ObjectProperties {
    public readonly ushort ObjectType;
    public readonly string ObjectId;
    
    public readonly string DisplayId;
    public readonly string DisplayName;
    
    public readonly Dictionary<byte, ProjectileProperties> Projectiles;
    
    public readonly PlayerProperties PlayerProperties;
    public readonly ConnectedProperties ConnectedProperties;
    public readonly WhileMovingProperties WhileMoving;

    public readonly string Class;
    public readonly string Group;
    public readonly string Model;
    public readonly float Rotation;
    public readonly float AngleCorrection;
    public readonly int NumProjectiles;
    public readonly float ArcGap;

    public readonly bool IsPlayer;
    public readonly bool IsEnemy;
    public readonly bool IsAlly;
    public readonly bool IsInvincible; // always, without the condition effect

    public readonly bool EnemyOccupySquare;
    public readonly bool OccupySquare;
    public readonly bool FullOccupy;

    public readonly bool Static;
    public readonly bool NoMiniMap;
    public readonly bool DrawOnGround;
    public readonly bool Flying;
    public readonly float Z;
    public readonly bool ProtectFromSink;

    public readonly int MinSize;
    public readonly int MaxSize;
    public readonly int SizeStep;
    public readonly int ShadowSize;
    public readonly uint ShadowColor;

    public readonly uint BloodColor;
    public readonly float BloodProb; // for each particle, the rest have the color of its sprite
    public readonly bool DontFaceAttacks;
    public readonly bool DrawUnder; // everything else that's standing
    
    public readonly string Description;
    public readonly int Price;
    
    public readonly ushort PlayerClassType;
    public readonly bool Skin;
    public readonly bool NoSkinSelect;

    public readonly bool Container;
    public readonly bool LockedPortal;
    public readonly bool RealmPortal;
    public readonly bool ShowName; // the one from the server, below it
    
    public readonly bool Loot;
    public readonly string HitSound;
    public readonly string DeathSound;
    public readonly string ShootSound;
    public readonly Dictionary<int, string> Sounds; // played by abilities and the server

    public readonly List<int> SlotTypes;
    public readonly List<ushort?> Equipment;

    public ObjectProperties(XElement e) {
        ObjectType = e.GetAttribute<ushort>("type");
        ObjectId = e.GetAttribute<string>("id");
        
        DisplayId = e.GetValue<string>("DisplayId");
        DisplayName = string.IsNullOrWhiteSpace(DisplayId) || DisplayId.StartsWith('{') ? ObjectId : DisplayId; // {textiles.Large_Cloth} is a key for a language file we don't have
        
        Projectiles = [];
        var size = e.GetValue("Size", 100);
        foreach (var proj in e.Elements("Projectile")) {
            var props = new ProjectileProperties(proj, size);
            Projectiles.TryAdd((byte)props.BulletType, props);
        }
        NumProjectiles = e.GetValue("NumProjectiles", 1);
        ArcGap = e.GetValue("ArcGap", 11.25f);

        Class = e.GetValue<string>("Class");
        Group = e.GetValue<string>("Group");
        Model = e.GetValue<string>("Model");
        Rotation = e.GetValue<float>("Rotation");
        AngleCorrection = e.GetValue<float>("AngleCorrection");

        IsPlayer = e.GetValue<bool>("Player");
        IsEnemy = e.GetValue<bool>("Enemy");
        IsAlly = e.GetValue<bool>("Ally");
        IsInvincible = e.HasElement("Invincible");
        
        if (IsPlayer) {
            PlayerProperties = new PlayerProperties(e);
        }

        if (Class == "ConnectedWall") {
            ConnectedProperties = new ConnectedProperties(e);
        }
        
        EnemyOccupySquare = e.GetValue<bool>("EnemyOccupySquare");
        OccupySquare = e.GetValue<bool>("OccupySquare");
        FullOccupy = e.GetValue<bool>("FullOccupy");

        Static = e.GetValue<bool>("Static");
        NoMiniMap = e.GetValue<bool>("NoMiniMap");
        DrawOnGround = e.GetValue<bool>("DrawOnGround");
        Flying = e.HasElement("Flying");
        ProtectFromSink = e.HasElement("ProtectFromSink");
        Z = e.GetValue("Z", 0f);

        if (e.GetElement("WhileMoving", out var whileMoving)) {
            WhileMoving = new WhileMovingProperties(whileMoving);
        }
        
        if (e.HasElement("Size")) {
            MinSize = MaxSize = size;
        } else {
            MinSize = e.GetValue("MinSize", 100);
            MaxSize = e.GetValue("MaxSize", 100);
        }
        SizeStep = e.GetValue("SizeStep", 5);
        ShadowSize = e.GetValue("ShadowSize", 100);
        ShadowColor = e.GetValue<uint>("ShadowColor") & 0xFFFFFF;
        BloodColor = e.GetValue("BloodColor", 0xFF0000u) & 0xFFFFFF;
        BloodProb = e.GetValue<float>("BloodProb");
        DontFaceAttacks = e.HasElement("DontFaceAttacks");
        DrawUnder = e.HasElement("DrawUnder");
        
        Description = e.GetValue<string>("Description");
        Price = e.GetValue<int>("Price");
        
        PlayerClassType = e.GetValue<ushort>("PlayerClassType");
        Skin = e.GetValue<bool>("Skin");
        NoSkinSelect = e.HasElement("NoSkinSelect");

        Loot = e.HasElement("Loot");
        if (Class is "Character" or "Player") { // nothing else has a sound for it
            HitSound = e.GetValue("HitSound", "monster/default_hit");
            DeathSound = e.GetValue("DeathSound", "monster/default_death");
        }
        ShootSound = e.GetValue<string>("OldSound"); // weapons have a <Sound> too, but it's never used

        Sounds = [];
        foreach (var sound in e.Elements("Sound")) {
            Sounds[sound.GetAttribute<int>("id")] = sound.Value;
        }

        SlotTypes = [];
        var slotTypes = e.GetValue<string>("SlotTypes");
        if (slotTypes != null) {
            foreach (var slot in slotTypes.Split(',')) {
                SlotTypes.Add(int.Parse(slot));
            }
        }

        Container = e.HasElement("Container");
        LockedPortal = e.HasElement("LockedPortal");
        RealmPortal = e.HasElement("RealmPortal");
        ShowName = RealmPortal || e.HasElement("ShowName") || e.HasElement("NexusPortal");

        Equipment = [];
        var equipment = e.GetValue<string>("Equipment");
        if (equipment != null) {
            foreach (var equip in equipment.Split(',')) {
                var clean = equip.Replace(" ", "");
                if (clean == "-1") {
                    Equipment.Add(null);
                    continue;
                }
                
                var objectType = Convert.ToUInt16(clean, Alloy.Common.Utils.GetBase(clean));
                Equipment.Add(objectType);
            }
        }
    }

    public int GetSize() {
        if (MinSize == MaxSize) {
            return MinSize;
        }
        
        var maxSteps = (MaxSize - MinSize) / SizeStep;
        return MinSize + (int)(Random.Shared.NextSingle() * maxSteps) * SizeStep;
    }
}