using AlloyClient.Assets.Libraries;
using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking;
using AlloyClient.Networking.Enums;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.ParticleEffects;
using AlloyClient.Ui.Character;
using System.Collections.Generic;
using System.Linq;
using AlloyClient.Data;
using AlloyClient.Rendering;
using AlloyClient.Game.Objects.Components;
using AlloyClient.Game.Objects.Util;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;
using Alloy.Engine;
using Alloy.UiLib.Signals;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Game.Objects;

public class Player : Entity {
    
    public const int TeleportCooldownMs = 10 * 1000;
    public const float MaxSinkLevel = 18;
    public const uint PartyNameColor = 0xB478FF; // same as the party chat
    public const int LowOxygen = 20; // the screen starts to turn red

    private const float LowHpPart = 0.2f;

    private const uint GuildNameColor = 0xA6FF5D;
    private const uint DefaultNameColor = 0xFCDF00;
    private const double SinkInterval = 200; // between each level
    private const float SlideStepMs = 1000f / 60; // SlideAmount is how much speed is left after this long
    private const float MinSlideSpeed = 0.00012f;
    
    public const int MaxProjectiles = 2000; // shots from the server have higher ids
    private const float SkinHeight = 8f; // in pixels, skins with more of them are scaled down
    private const float LargeSkinScale = 0.75f;
    private const float MoveThreshold = 0.4f;
    private const int FocusedSpeed = 15;
    private const float MinMoveSpeed = 0.004f;
    private const float MaxMoveSpeed = 0.0096f;
    private const float MaxUseDistance = 19f; // the server doesn't accept anything further than 20
    private const float UnstableRange = 5f;
    private const float MinAttackFreq = 0.0015f;
    private const float MaxAttackFreq = 0.008f;
    private const float MinAttackMult = 0.5f;
    private const float MaxAttackMult = 2f; // with 75 attack
    private const float InspiredSpeedMult = 1.25f; // same as the server

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(Player));

    public float Rotate;
    
    public Vector2 RelativeMoveVector;

    public float MovementMultiplier = 1;

    public bool Focused;

    public int SinkLevel;
    private double _nextSink;

    public bool Locked;

    public bool Ignored;

    public ushort NextBulletId = 0;

    #region StatData

    public int MaxMp;
    public int Mp;
    public int Attack;
    public int Speed;
    public int Dexterity;
    public int Vitality;
    public int Wisdom;

    public int MaxHpBoost;
    public int MaxMpBoost;
    public int AttackBoost;
    public int DefenseBoost;
    public int SpeedBoost;
    public int DexterityBoost;
    public int VitalityBoost;
    public int WisdomBoost;
    
    public double AttackPeriod;
    public double AttackStart;

    public int AccountId;

    public int NextLevelExp;
    public int Experience;

    public int Stars;

    public int Credits;

    public int Fame;
    public int CurrentFame;
    public int FameGoal;

    public bool NameChosen = true;

    public string Guild;
    public int GuildRank;

    public int QuestId; // only known for ours, 0 when there isn't any

    public int OxygenBar = -1; // up to 100, -1 in maps where it isn't needed

    public int HealthStackCount;
    public int MagicStackCount;
    public readonly Signal PotionUpdate = new();

    public ushort Skin;
    private bool _isHexed;

    public int PartyId;

    public int LootDropBoostTime; // seconds left, only known for ours
    public int LootTierBoostTime;

    public int XpBoostTime; // -1 when it's permanent

    public bool HasBackPack;

    public bool IsFellowGuild => !string.IsNullOrEmpty(Guild) && this != Map.LocalPlayer && Guild == Map.LocalPlayer?.Guild;

    public bool IsPartyMember => PartyId != 0 && this != Map.LocalPlayer && PartyId == Map.LocalPlayer?.PartyId;

    public uint NameColor => IsPartyMember ? PartyNameColor : IsFellowGuild ? GuildNameColor : DefaultNameColor;

    #endregion
    
    private double _nextAbilityAt;
    private bool _isHoldingAbility; // only for items that wait for the key to be released

    public double AbilityCooldown { get; private set; } // ms

    public double MsUntilAbility => Math.Max(0, _nextAbilityAt - Main.GetTime());

    public bool CanUseAbilities => !HasConditionEffect(ConditionEffect.Silenced) && !HasConditionEffect(ConditionEffect.Stasis) && !HasConditionEffect(ConditionEffect.Paused);

    private double _nextTeleportAt;

    public double MsUntilTeleport => Math.Max(0, _nextTeleportAt - Main.GetTime());
    
    private NameTag _nameTag;
    private StatBar _mpBar;
    private StatBar _oxygenBar;
    
    public AtlasData DyeTextureR { get; private set; }
    public AtlasData DyeTextureG { get; private set; }
    public AtlasData DyeTextureB { get; private set; }

    private ItemDesc _previewedDye; // sold by the merchant next to us

    private double _nextRandomDyes;
    
    protected override void InitRenderState() {
        base.InitRenderState();

        _nameTag = new NameTag(Name);
        _mpBar = new StatBar(Color.RGB(0x6084E0));
        _oxygenBar = new StatBar(Color.RGB(0x26CAFF));
    }

    protected override void OnNameChanged(string name) {
        _nameTag.SetName(name);

        // Renamed while playing. It's also what we log in with
        if (this == Map.LocalPlayer && GlobalData.TryGet<LoginData>(out var login) && login.Username != name) {
            GlobalData.Add(new LoginData(name, login.Password));
            Settings.SaveLocalAccount();
        }
    }
    
    protected override int GetSinkLevel() => SinkLevel;

    protected override void DrawEntityComponents(List<EntityVertexData> targets, double time, ref float heightOffset) {
        var pos = RenderState.Position;
        var info = RenderInfo.SortIdAlpha;
        
        if (this != Map.LocalPlayer || Settings.ShowEntityNames && AccountData.HasAdminRank) {
            const float gap = 2 * Camera.EntityPixel;
            _nameTag.SetColor(NameColor);
            _nameTag.SetStars(Stars);
            _nameTag.Draw(pos, info, heightOffset + gap, targets, time);
            heightOffset += gap + _nameTag.Height;
        }
        
        base.DrawEntityComponents(targets, time, ref heightOffset);
        
        if (MaxMp != 0 && AreBarsShown()) {
            _mpBar.SetFill(1f * Mp / MaxMp);
            _mpBar.Draw(pos, info, heightOffset, targets, time);
            heightOffset += _mpBar.Height;
        }

        if (OxygenBar >= 0) {
            _oxygenBar.Background = Color.RGB((uint)(0x11 + (0xFF - 0x11) * GetDrowning(time)) << 16 | 0x1111); // blinks red
            _oxygenBar.SetFill(Math.Min(OxygenBar / 100f, 1f));
            _oxygenBar.Draw(pos, info, heightOffset, targets, time);
            heightOffset += _oxygenBar.Height;
        }
    }

    /// <summary> How red the screen has to be, it blinks more the less oxygen is left </summary>
    public float GetDrowning(double time) {
        if (OxygenBar is < 0 or >= LowOxygen) {
            return 0f;
        }

        return (LowOxygen - OxygenBar) / (float)LowOxygen * (float)Math.Abs(Math.Sin(time / 300));
    }

    private bool IsHpLow => Hp > 0 && Hp < MaxHp * LowHpPart;

    /// <summary> How red the edges of the screen have to be, for as long as there's only a bit of HP left </summary>
    public float GetHurt(double time) => Settings.HurtFlash && IsHpLow ? 0.35f + 0.25f * (float)Math.Sin(time / 200) : 0f;

    protected override uint GetFlashColor(double time) {
        var color = base.GetFlashColor(time);
        if (color != 0 || !IsHpLow) {
            return color;
        }

        return new Color((byte)0xFF, (byte)0, (byte)0, (byte)(Math.Abs(Math.Sin(time / 200)) * 128)).PackedValue;
    }

    public override void Draw(List<EntityVertexData> targets, double time) {
        DrawEntity(targets, time);

        var offset = SpriteBottom + (this == Map.LocalPlayer ? BarOffset : 0);
        
        DrawEntityComponents(targets, time, ref offset);
    }

    private void HandleRelativeMovement(double time, double dt) {
        float angle = Settings.CameraAngle;

        if (Rotate != 0) {
            angle = (float) (angle + dt * Settings.RotateSpeed * Rotate);
            Settings.CameraAngle.Set((angle % MathHelper.TwoPi + MathHelper.TwoPi) % MathHelper.TwoPi);
        }
        
        UpdateMovementVector(angle, dt);

        if (TextureData.HasAnimationData && this == Map.LocalPlayer) {
            AnimateCharacter(time);
        }

        WalkTo((float) (Position.X + dt * MovementVector.X), (float) (Position.Y + dt * MovementVector.Y));
        //SetDrawPosition(Position.X, Position.Y, Z);
    }

    // TODO: Madness debuffs and dashes
    private void UpdateMovementVector(float cameraAngle, double dt) {
        if (Tile == null || CameraTarget.IsSpectating) {
            MovementVector = Vector2.Zero;
            return;
        }

        var ground = Tile.GroundProperties;
        var target = Vector2.Zero;
        if (RelativeMoveVector != Vector2.Zero) {
            var angle = cameraAngle + MathF.Atan2(RelativeMoveVector.Y, RelativeMoveVector.X);
            target = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * GetMoveSpeed();
        }

        if (ground.SlideAmount > 0) {
            var slide = MathF.Pow(ground.SlideAmount, (float)(dt / SlideStepMs)); // so it slides as far at any frame rate
            MovementVector *= slide;
            if (target == Vector2.Zero) {
                if (MovementVector.LengthFast <= MinSlideSpeed) {
                    MovementVector = Vector2.Zero;
                }
            } else if (MovementVector.LengthFast < target.LengthFast) {
                MovementVector += target * (1 - slide);
            }
        } else {
            MovementVector = target;
        }

        if (ground.Push) { // the opposite way of the animation, that's also where the texture looks like it's moving
            MovementVector -= new Vector2(ground.Animate.DeltaX, ground.Animate.DeltaY) / 1000f;
        }
    }

    public override bool Update(double time, double dt) {
        if (ObjectId == Map.LocalPlayerId) {
            HandleRelativeMovement(time, dt);
            UpdateDyePreview();
            if (Settings.RandomizeDyes && Main.GetTime() >= _nextRandomDyes) {
                RandomizeDyes();
            }
        } else if (!base.Update(time, dt)) {
            return false;
        }
        Effect?.Update(time, dt);
        return true;
    }

    // Next to a merchant that sells dyes or cloths, we look like we're already wearing them
    private void UpdateDyePreview() {
        var isNearMerchant = EntityUtils.FindClosestInteractableInRadius(Position, 1f, out var entity) && entity is Merchant;
        var dye = isNearMerchant ? ObjectLibrary.GetItem(((Merchant)entity).SoldType) : null;
        if (dye == _previewedDye) {
            return;
        }

        _previewedDye = dye;
        ApplyDyes();
    }

    private void ApplyDyes() {
        var red = _previewedDye is { Texture1: not 0 } ? ObjectLibrary.GetDye(_previewedDye.Texture1) : DyeTextureR;
        var green = _previewedDye is { Texture2: not 0 } ? ObjectLibrary.GetDye(_previewedDye.Texture2) : DyeTextureG;
        RenderState.SetDyes(red, green, DyeTextureB);
    }

    private void RandomizeDyes() {
        _nextRandomDyes = Main.GetTime() + 1000;

        var dyes = ObjectLibrary.TypeToItem.Values.Where(item => item.Texture1 != 0).ToArray(); // dyes and cloths
        DyeTextureR = ObjectLibrary.GetDye(dyes[Random.Shared.Next(dyes.Length)].Texture1);
        DyeTextureG = ObjectLibrary.GetDye(dyes[Random.Shared.Next(dyes.Length)].Texture1);
        ApplyDyes();
    }

    public override void UpdateStats(StatData[] statData, int offset, int count) {
        var (oldLevel, oldExperience, oldFame) = (Level, Experience, CurrentFame);
        base.UpdateStats(statData, offset, count);
        if (Level > oldLevel && oldLevel != 0) { // it's 0 until we get to know the player
            ShowLevelUp();
        }

        #region Parse StatData

        for (var i = 0; i < count; i++) {
            var stat = statData[offset + i];
            switch (stat.Type) {
                case StatsType.MaximumMp:
                    MaxMp = stat.Value;
                    break;
                case StatsType.Mp:
                    Mp = stat.Value;
                    break;
                case StatsType.Attack:
                    Attack = stat.Value;
                    break;
                case StatsType.Speed:
                    Speed = stat.Value;
                    break;
                case StatsType.Dexterity:
                    Dexterity = stat.Value;
                    break;
                case StatsType.Vitality:
                    Vitality = stat.Value;
                    break;
                case StatsType.Wisdom:
                    Wisdom = stat.Value;
                    break;
                case StatsType.MaxHpBonus:
                    MaxHpBoost = stat.Value;
                    break;
                case StatsType.MaxMpBonus:
                    MaxMpBoost = stat.Value;
                    break;
                case StatsType.AttackBonus:
                    AttackBoost = stat.Value;
                    break;
                case StatsType.DefenseBonus:
                    DefenseBoost = stat.Value;
                    break;
                case StatsType.SpeedBonus:
                    SpeedBoost = stat.Value;
                    break;
                case StatsType.DexterityBonus:
                    DexterityBoost = stat.Value;
                    break;
                case StatsType.VitalityBonus:
                    VitalityBoost = stat.Value;
                    break;
                case StatsType.WisdomBonus:
                    WisdomBoost = stat.Value;
                    break;
                case StatsType.AccountId:
                    AccountId = stat.Value;
                    Locked = PartyData.LockedPlayers.Contains(AccountId);
                    Ignored = PartyData.IgnoredPlayers.Contains(AccountId);
                    break;
                case StatsType.NextLevelXp:
                    NextLevelExp = stat.Value;
                    break;
                case StatsType.Experience:
                    Experience = stat.Value;
                    break;
                case StatsType.NumStars:
                    Stars = stat.Value;
                    break;
                case StatsType.Credits:
                    Credits = stat.Value;
                    break;
                case StatsType.Fame:
                    Fame = stat.Value;
                    break;
                case StatsType.CharFame:
                    CurrentFame = stat.Value;
                    break;
                case StatsType.NextClassQuestFame:
                    FameGoal = stat.Value;
                    break;
                case StatsType.Guild:
                    if (Guild != stat.Text)
                        Guild = string.Intern(stat.Text);
                    break;
                case StatsType.GuildRank:
                    GuildRank = stat.Value;
                    break;
                case StatsType.PartyId:
                    PartyId = stat.Value;
                    break;
                case StatsType.QuestId:
                    QuestId = stat.Value;
                    break;
                case StatsType.Oxygen:
                    OxygenBar = stat.Value;
                    break;
                case StatsType.HealthPotionStack:
                    HealthStackCount = stat.Value;
                    PotionUpdate.Dispatch();
                    break;
                case StatsType.MagicPotionStack:
                    MagicStackCount = stat.Value;
                    PotionUpdate.Dispatch();
                    break;
                case StatsType.Skin:
                    SetSkin((ushort)stat.Value);
                    break;
                case StatsType.Texture1:
                    DyeTextureR = ObjectLibrary.GetDye(stat.Value);
                    ApplyDyes();
                    break;
                case StatsType.Texture2:
                    DyeTextureG = ObjectLibrary.GetDye(stat.Value);
                    ApplyDyes();
                    break;
                case StatsType.LootDropBoostTime:
                    LootDropBoostTime = stat.Value;
                    break;
                case StatsType.LootTierBoostTime:
                    LootTierBoostTime = stat.Value;
                    break;
                case StatsType.XpBoostTime:
                    XpBoostTime = stat.Value;
                    break;
                case StatsType.HasBackpack:
                    HasBackPack = stat.Value != 0;
                    // add backpack signal
                    break;
            }
        }

        #endregion

        if (this == Map.LocalPlayer && oldLevel != 0) {
            ShowGains(Level == oldLevel ? Experience - oldExperience : 0, CurrentFame - oldFame); // the XP starts over with each level
        }

        UpdateHexed();
    }

    private void ShowGains(int xp, int fame) {
        var isXpShown = xp > 0 && (Level < Const.MaxLevel || Settings.ShowXpAtMaxLevel);
        if (isXpShown) {
            NotificationLayer.AddXpGain(this, xp);
        }

        if (fame > 0 && Settings.ShowFameGain) {
            NotificationLayer.AddFameGain(this, fame, isXpShown);
        }
    }

    private void ShowLevelUp() {
        var isLocal = this == Map.LocalPlayer;
        if (isLocal) {
            Audio.PlayEffect("level_up");
        }

        if (isLocal || Settings.AllyParticles) {
            Map.AddParticleEffect(new LevelUpEffect(this));
        }

        if (isLocal || Settings.AllyNotifications) {
            NotificationLayer.AddLevelUp(this);
        }
    }

    // Hexed players look like something random
    private void UpdateHexed() {
        var isHexed = HasConditionEffect(ConditionEffect.Hexed);
        if (isHexed == _isHexed) {
            return;
        }

        _isHexed = isHexed;
        var types = ObjectLibrary.HexableTypes;
        if (isHexed && types.Count > 0) {
            SetLook(types[Random.Shared.Next(types.Count)]);
        } else {
            SetSkin(Skin);
        }
    }

    public override AtlasData GetTexture(double time, out bool attackFrame, out bool flipped) {
        
        var action = AnimationType.Stand;
        var idx = 0d;
        
        if (time < AttackStart + AttackPeriod) {
            action = AnimationType.Attack;
            idx = (time - AttackStart) % AttackPeriod / AttackPeriod;
            FacingAngle = AttackAngle;
        } else if (MovementVector != Vector2.Zero) {
            var walkPer = 3.5f / GetMoveSpeed();
            FacingAngle = MathF.Atan2(MovementVector.Y, MovementVector.X);
            action = AnimationType.Walk;
            idx = time % walkPer / walkPer;
        }

        var texture = TextureData.AnimatedTextures.TextureFromFacing(FacingAngle, action, (float) idx, out var frame, out flipped);
        attackFrame = frame == TextureHelper.WideFrame;

        if (TextureData.HasMaskData) {
            RenderState.SetMask(TextureData.MaskTextures.FramesFromFacing(FacingAngle, out _)[frame]);
        }

        return texture;
    }

    private void SetSkin(ushort skin) {
        Skin = skin;
        if (!_isHexed) {
            SetLook(skin == 0 ? Type : skin); // 0 = classic
        }
    }

    private void SetLook(ushort type) {
        TextureData = ObjectLibrary.TypeToTextureData.GetValueOrDefault(type) ?? ObjectLibrary.TypeToTextureData[Type]; // classic when it's unknown
        CurrentTexture = TextureData.HasAnimationData ? TextureData.AnimatedTextures.FaceRight[0] : TextureData.GetTexture();
        RenderState.SetMask(TextureData.HasMaskData ? TextureData.MaskTextures.FaceRight[0] : new AtlasData());
        TextureScale = !_isHexed && CurrentTexture.RawH() - SpriteAtlasData.Padding * 2 > SkinHeight ? LargeSkinScale : 1f;
        SetTexture(CurrentTexture, false);
    }

    private void WalkTo(float x, float y) {
        var pos = ModifyMove(x, y);
        MoveTo(pos.X, pos.Y);
    }

    private float AttackFrequency() {
        if (HasConditionEffect(ConditionEffect.Dazed)) {
            return MinAttackFreq;
        }
        
        var attFreq = MinAttackFreq + Dexterity / 75f * (MaxAttackFreq - MinAttackFreq);

        if (HasConditionEffect(ConditionEffect.Berserk))
            attFreq *= 1.25f;
        
        return attFreq;
    }
    
    // Same as the server
    private float AttackMultiplier() {
        if (HasConditionEffect(ConditionEffect.Weak)) {
            return MinAttackMult;
        }

        var mult = MinAttackMult + Attack / 75f * (MaxAttackMult - MinAttackMult);

        if (HasConditionEffect(ConditionEffect.Damaging))
            mult *= 1.5f;

        return mult;
    }

    public void Shoot(float attackAngle, GameTime gameTime) {
        if (HasConditionEffect(ConditionEffect.Stunned) || HasConditionEffect(ConditionEffect.Paused))
            return;
        
        var item = Equipment[0];

        if (item == null)
            return;

        var temp = AttackFrequency();
        
        AttackPeriod = 1 / temp * (1 / item.RateOfFire);

        if (gameTime.TotalMs < AttackStart + AttackPeriod)
            return;

        AttackAngle = attackAngle;
        AttackStart = gameTime.TotalMs;
        
        var props = ObjectLibrary.TypeToObjectProps[item.ObjectType];
        
        var projType = ObjectLibrary.IdToObjectType[props.Projectiles[0].ObjectId];
        var objProps =  ObjectLibrary.TypeToObjectProps[projType];
        var projProps = props.Projectiles[0];

        Audio.PlayWeaponEffect(props.ShootSound);

        var speedMult = HasConditionEffect(ConditionEffect.Inspired) ? InspiredSpeedMult : 1f;

        for (int i = 0; i < item.NumProjectiles; i++) {
            var arc = MathHelper.DegreesToRadians(item.ArcGap) * (item.NumProjectiles - 1);
            var startAngle = AttackAngle - arc / 2;
            var angle = startAngle + MathHelper.DegreesToRadians(item.ArcGap) * i;

            var bId = GetBulletId();
            var proj = ObjectPools.Projectiles.Pop();
            var dmg = (int)(Map.DamageRandom.NextRange(projProps.MinDamage, projProps.MaxDamage) * AttackMultiplier());
            proj.Reset(bId, dmg, angle * MathHelper.RadToDeg, this, objProps, projProps, projProps.Path.Clone().MultiplySpeed(speedMult), Position);
            Map.AddProjectile(proj);
            
            var shoot = PlayerShoot.CreatePacket();
            shoot.Angle = angle;
            
            Client.QueuePacket(shoot);
        }
    }

    /// <summary> For other players, ours has <see cref="Shoot"/> </summary>
    /// <param name="angle"> In radians, already has the arc </param>
    public void ShowShot(ItemDesc item, ushort bulletId, float angle, int damage, bool isInspired) {
        var props = ObjectLibrary.TypeToObjectProps[item.ObjectType];
        if (!props.Projectiles.TryGetValue(0, out var projProps) || !ObjectLibrary.IdToObjectType.TryGetValue(projProps.ObjectId, out var projType)) {
            return;
        }

        AttackPeriod = 1 / AttackFrequency() * (1 / item.RateOfFire);
        AttackAngle = angle;
        AttackStart = Main.GetTime();

        var proj = ObjectPools.Projectiles.Pop();
        var path = projProps.Path.Clone().MultiplySpeed(isInspired ? InspiredSpeedMult : 1f);
        proj.Reset(bulletId, damage, angle * MathHelper.RadToDeg, this, ObjectLibrary.TypeToObjectProps[projType], projProps, path, Position);
        Map.AddProjectile(proj);
    }

    /// <summary> Returns whether it was used, the server does the rest </summary>
    /// <param name="isFirstTry"> It's tried again every frame while the key is down, without a sound </param>
    public bool UseAbility(Vector2 target, double time, bool isFirstTry) {
        var item = Equipment[ItemUse.AbilitySlot];
        if (item is not { Usable: true } || !CanUseAbilities) {
            return false;
        }

        target = GetUsePosition(target);
        var isReady = time >= _nextAbilityAt && CanLand(item, target);
        if (!isReady || Mp < item.MpCost) {
            if (isFirstTry) {
                Audio.PlayEffect(isReady ? "no_mana" : "error");
            }

            return false;
        }

        AbilityCooldown = item.Cooldown * 1000;
        _nextAbilityAt = time + AbilityCooldown;
        _isHoldingAbility = item.MultiPhase;
        ItemUse.Use(ObjectId, ItemUse.AbilitySlot, target);
        if (!item.MultiPhase) { // the others shoot when the key is released
            PlayAbilitySound(item);
        }

        return true;
    }

    private static void PlayAbilitySound(ItemDesc item) => Audio.PlayEffect(ObjectLibrary.TypeToObjectProps[item.ObjectType].Sounds.GetValueOrDefault(0));

    private bool CanLand(ItemDesc item, Vector2 target) {
        foreach (var effect in item.ActivateEffects) {
            if (effect.Effect != "Teleport") {
                continue;
            }

            var landing = effect.MaximumDistance > 0 ? ClampDistance(target, effect.MaximumDistance) : target;
            if (!IsValidPosition(landing.X, landing.Y)) {
                return false;
            }
        }

        return true;
    }

    public void ReleaseAbility(Vector2 target) {
        if (!_isHoldingAbility) {
            return;
        }

        _isHoldingAbility = false;
        ItemUse.Use(ObjectId, ItemUse.AbilitySlot, GetUsePosition(target), UseType.END_USE);

        var item = Equipment[ItemUse.AbilitySlot];
        if (item == null) {
            return;
        }

        if (Mp < item.MpEndCost) {
            Audio.PlayEffect("no_mana");
        } else {
            PlayAbilitySound(item);
        }
    }

    private Vector2 GetUsePosition(Vector2 target) {
        if (HasConditionEffect(ConditionEffect.Unstable)) {
            return Position + new Vector2(Random.Shared.PlusMinus(UnstableRange), Random.Shared.PlusMinus(UnstableRange));
        }

        return ClampDistance(target, MaxUseDistance);
    }

    private Vector2 ClampDistance(Vector2 target, float maxDistance) {
        var offset = target - Position;
        var distance = offset.Length;
        return distance <= maxDistance ? target : Position + offset / distance * maxDistance;
    }

    private Vector2 ModifyMove(float x, float y) {
        if (HasConditionEffect(ConditionEffect.Paralyzed) || HasConditionEffect(ConditionEffect.Petrify) || HasConditionEffect(ConditionEffect.Stasis)) {
            return Position;
        }

        var result = new Vector2();

        var dX = x - Position.X;
        var dY = y - Position.Y;

        if (dX < MoveThreshold && dX > -MoveThreshold && dY < MoveThreshold && dY > -MoveThreshold) {
            result = ModifyStep(x, y);
            return result;
        }

        result.X = Position.X;
        result.Y = Position.Y;

        var stepSize = MoveThreshold / Math.Max(Math.Abs(dX), Math.Abs(dY));
        var d = 0.0f;
        var done = false;

        while (!done) {
            if (d + stepSize >= 1) {
                stepSize = 1 - d;
                done = true;
            }

            result = ModifyStep(result.X + dX * stepSize, result.Y + dY * stepSize);
            d += stepSize;
        }

        return result;
    }

    // Try to keep it as close to the original as possible?
    // Don't wanna mess with it too much.
    // ReSharper disable PossibleLossOfFraction
    // ReSharper disable CompareOfFloatsByEqualityOperator
    private Vector2 ModifyStep(float x, float y) {
        var xCross = Position.X % 0.5f == 0 && x != Position.X || (int) (Position.X / 0.5f) != (int) (x / 0.5f);
        var yCross = Position.Y % 0.5f == 0 && y != Position.Y || (int) (Position.Y / 0.5f) != (int) (y / 0.5f);

        if (!xCross && !yCross || IsValidPosition(x, y)) {
            return new Vector2(x, y);
        }

        float nextXBorder = 0;
        float nextYBorder = 0;

        if (xCross) {
            nextXBorder = x > Position.X ? (int) (x * 2) / 2f : (int) (Position.X * 2) / 2f;

            if ((int) nextXBorder > (int) Position.X) {
                nextXBorder -= 0.01f;
            }
        }

        if (yCross) {
            nextYBorder = y > Position.Y ? (int) (y * 2) / 2f : (int) (Position.Y * 2) / 2f;

            if ((int) nextYBorder > (int) Position.Y) {
                nextYBorder -= 0.01f;
            }
        }

        if (!xCross) {
            if (Tile.GroundProperties.SlideAmount == 0) {
                return new Vector2(x, nextYBorder);
            }

            MovementVector *= -0.5f;
            MovementVector.X *= -1f;

            return new Vector2(x, nextYBorder);
        }

        if (!yCross) {
            if (Tile.GroundProperties.SlideAmount == 0) {
                return new Vector2(nextXBorder, y);
            }

            MovementVector *= -0.5f;
            MovementVector.Y *= -1f;

            return new Vector2(nextXBorder, y);
        }

        var xBorderDist = x > Position.X ? x - nextXBorder : nextXBorder - x;
        var yBorderDist = y > Position.Y ? y - nextYBorder : nextYBorder - y;

        if (xBorderDist > yBorderDist) {
            if (IsValidPosition(x, nextYBorder)) {
                return new Vector2(x, nextYBorder);
            }

            if (IsValidPosition(nextXBorder, y)) {
                return new Vector2(nextXBorder, y);
            }
        }
        else {
            if (IsValidPosition(nextXBorder, y)) {
                return new Vector2(nextXBorder, y);
            }

            if (IsValidPosition(x, nextYBorder)) {
                return new Vector2(x, nextYBorder);
            }
        }

        return new Vector2(nextXBorder, nextYBorder);
    }

    private bool IsValidPosition(float x, float y) {
        var tile = Map.LookupTile((int) x, (int) y);

        if (Tile != tile && (tile == null || !tile.IsWalkable())) {
            return false;
        }

        var xFrac = x - (int) x;
        var yFrac = y - (int) y;

        if (xFrac < 0.5) {
            if (IsFullOccupy(x - 1, y)) {
                return false;
            }

            if (yFrac < 0.5) {
                if (IsFullOccupy(x, y - 1) || IsFullOccupy(x - 1, y - 1)) {
                    return false;
                }
            }
            else if (yFrac > 0.5) {
                if (IsFullOccupy(x, y + 1) || IsFullOccupy(x - 1, y + 1)) {
                    return false;
                }
            }
        }
        else if (xFrac > 0.5) {
            if (IsFullOccupy(x + 1, y)) {
                return false;
            }

            if (yFrac < 0.5) {
                if (IsFullOccupy(x, y - 1) || IsFullOccupy(x + 1, y - 1)) {
                    return false;
                }
            }
            else if (yFrac > 0.5) {
                if (IsFullOccupy(x, y + 1) || IsFullOccupy(x + 1, y + 1)) {
                    return false;
                }
            }
        }
        else if (yFrac < 0.5) {
            if (IsFullOccupy(x, y - 1)) {
                return false;
            }
        }
        else if (yFrac > 0.5) {
            if (IsFullOccupy(x, y + 1)) {
                return false;
            }
        }

        return true;
    }

    public void SetRelativeMovement(float rotate, float relMoveVecX, float relMoveVecY) {
        Rotate = rotate;
        RelativeMoveVector.X = relMoveVecX;
        RelativeMoveVector.Y = relMoveVecY;

        if (HasConditionEffect(ConditionEffect.Confused)) {
            var temp = RelativeMoveVector.X;
            RelativeMoveVector.X = -RelativeMoveVector.Y;
            RelativeMoveVector.Y = -temp;
            Rotate = -Rotate;
        }
    }

    private float GetMoveSpeed() {
        if (HasConditionEffect(ConditionEffect.Slowed)) {
            return MinMoveSpeed * MovementMultiplier;
        }

        var speed = Focused ? FocusedSpeed : Speed;
        var moveSpeed = MinMoveSpeed + speed / 75f * (MaxMoveSpeed - MinMoveSpeed);

        if (HasConditionEffect(ConditionEffect.Speedy) || HasConditionEffect(ConditionEffect.NinjaSpeedy)) {
            moveSpeed *= 1.5f;
        }

        if (false) {
            // Bunny Speedy
            moveSpeed *= 1.2f;
        }

        return moveSpeed * MovementMultiplier;
    }

    public ushort GetBulletId() {
        if (NextBulletId >= MaxProjectiles)
            NextBulletId = 0;
        return NextBulletId++;
    }

    private static bool IsFullOccupy(float x, float y) {
        var tile = Map.LookupTile((int) x, (int) y);

        if (tile == null) {
            return true;
        }

        if (tile.Type == 255) {
            return true;
        }

        if (tile.OccupiedObject?.Properties.FullOccupy == true) {
            return true;
        }

        return false;
    }

    public void OnMove() {
        var tile = Map.LookupTile((int) Position.X, (int) Position.Y);

        if (tile == null) {
            return;
        }

        if (tile.GroundProperties is { Sinking: true }) {
            var now = Main.GetTime();
            if (now >= _nextSink) {
                SinkLevel = (int) MathF.Min(SinkLevel + 1, MaxSinkLevel);
                _nextSink = now + SinkInterval;
            }

            MovementMultiplier = 0.1f + (1 - SinkLevel / MaxSinkLevel) * (tile.GroundProperties.Speed - 0.1f);
        }
        else {
            SinkLevel = 0;
            MovementMultiplier = tile.GroundProperties.Speed;
        }
    }
    
    public bool CanTeleportTo(Player target) => target != this && Map.Players.ContainsKey(target.ObjectId) && !target.HasConditionEffect(ConditionEffect.Invisible);
    
    public bool TeleportTo(Player target) {
        if (MsUntilTeleport > 0) {
            AddErrorLine($"You can not teleport for another {(int)(MsUntilTeleport / 1000) + 1} seconds.");
            return false;
        }

        if (!CanTeleportTo(target)) {
            AddErrorLine(target.HasConditionEffect(ConditionEffect.Invisible) ? $"Can not teleport to {target.Name} while they are invisible." : $"Can not teleport to {target.Name}");
            return false;
        }

        var packet = Teleport.CreatePacket();
        packet.ObjectId = target.ObjectId;
        Client.QueuePacket(packet);

        _nextTeleportAt = Main.GetTime() + TeleportCooldownMs;
        return true;
    }

    public void ResetTeleportCooldown() => _nextTeleportAt = 0;

    public static void AddServerLine(string text) => ChatBox.AddChatLine.Dispatch(new ChatBoxLineData(Main.GetTime(), ChatBoxLine.ServerChatName, -1, "", text));

    public static void AddErrorLine(string text) => ChatBox.AddChatLine.Dispatch(new ChatBoxLineData(Main.GetTime(), ChatBoxLine.ErrorChatName, -1, "", text));

}