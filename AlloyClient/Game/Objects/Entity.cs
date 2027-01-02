using System.Collections.Generic;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Assets;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking.Enums;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.ParticleEffects;
using AlloyClient.Data;
using AlloyClient.Rendering;
using AlloyClient.Utils;
using AlloyClient.Game.Objects.Components;
using AlloyClient.Logging;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Ui.Character;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Game.Objects;

public class Entity {
    
    public const float AttackPeriod = 300;
    public const float DefaultScale = 100f;

    private const float UnderDepth = 0.95f; // farther than everything else, that ends at 0.9
    private const float InvisibleAlpha = 0.4f;
    private const float TickMs = 50; // between the server's ticks
    private const float LootSoundDistance = 10;
    private const float DeathSoundDistance = 15; // the server sends everything within 20
    private const double DeathSoundTime = 1000;
    private const string HallucinationSprites = "lofiChar8x8";
    private const int HallucinationCount = 239;
    private const float MaxHallucinationScale = 1.5f; // for sprites bigger than those
    private static readonly uint FrozenColor = new Color((byte)0x80, (byte)0x80, (byte)0x80, (byte)0xA0).PackedValue;
    private static readonly uint CursedColor = new Color((byte)0xC0, (byte)0x10, (byte)0x10, (byte)0x80).PackedValue;
    
    
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(Entity));

    public int ObjectId;
    public ushort Type;
    

    public float HeightOffset;
    public Vector2 Position;
    public float Rotation;
    public float X => Position.X;
    public float Y => Position.Y;
    public float Z;
    public bool Flying;

    public Vector2 MovementVector;

    public Vector2 CameraOffset; // only while the camera follows it, keeps it in place when the camera snaps to the nearest pixel

    // Our own player doesn't use these
    private Glide _glide;
    private Glide _lastGlide; // from the previous tick

    public MapTile Tile;
    public ObjectProperties Properties;
    
    public double AttackStart;
    public float AttackAngle;

    #region StatData

    public string Name;

    public int Texture1Id;
    public int Texture2Id;

    public int GlowColor;

    public int MaxHp;
    public int Hp;
    public int Defense;

    public int Size = 100;
    private float _normalSize = 100;

    /// <summary> For the ones that aren't sprites, 1 unless something changed their size </summary>
    protected float SizeRatio => Size / _normalSize;

    /// <summary> Static ones that aren't where they were at first, they don't have to line up with the tiles anymore </summary>
    protected bool HasMoved { get; private set; }

    /// <summary> Always stays in the same place, so it can be kept by chunk. See <see cref="RenderStorage"/> </summary>
    public bool IsScenery => Properties.Static && !HasMoved;

    /// <summary> Where the storage has it, null if it isn't there or it can move </summary>
    public SceneryChunk Scenery;

    protected Vector2 TileCorner => HasMoved ? Position - new Vector2(0.5f) : new Vector2((int)X, (int)Y);

    public int Level;

    private const int BackpackSlot = 12;

    public ItemDesc[] Equipment = new ItemDesc[20];
    private readonly string[] _itemDatas = new string[20]; // what the server sent for each item, see ItemData

    public ConditionEffectBucket EffectBuckets;

    public int ConnectType;

    public int PlayerHost;

    public bool PermaPet;

    public int MadnessPullRadius;
    public int MadnessPullMaxSpeed;

    public int QuestGlowColor;

    public int MinimumHp;

    public bool AllDebuffsImmune;

    public int DamagersCount;

    public int CustomTexture;

    public bool PortalUsable = true;

    public int OwnerAccountId = -1; // only containers have an owner, -1 is for everyone

    #endregion
    
    public bool Flipped;

    public float FacingAngle;
    
    public float DepthOffset;

    public ParticleEffect Effect;

    public readonly Dictionary<ProjectileKey, double> MultiHitUsed = [];

    public double NextNotification; // when the last one is out of the way
    public double NextEffectText;

    private double _lastHit = double.MinValue;
    
    
    
    // properties
    
    public TextureData TextureData;

    public AtlasData CurrentTexture;

    private FrameAnimator _animator; // null when it has no animations
    protected bool IsAnimated => _animator != null;
    private int _altTexture;


    // render related stuff
    
    public bool Visible { get; private set; }
    
    public virtual ModelType ModelType => ModelType.PbObject;
    
    protected EntityVertexData RenderState;
    protected EntityVertexInfo RenderInfo;
    
    protected float TextureScale = 1f; // on top of Size, for textures that shouldn't look bigger for having more pixels
    
    protected float SpriteBottom => SpriteAtlasData.Padding * Camera.EntityScale / 8 * (Size / DefaultScale) * TextureScale;
    protected const float BarOffset = 5 * Camera.EntityPixel;
    
    protected HpBar HpBar;
    protected EffectIcons EffectIcons;

    private NameTag _label; // only made once there's a name to show
    private string _labelText;

    private AtlasData _hallucination; // what it looks like while our player is hallucinating
    
    // functions
    
    public static Entity Create(ObjectProperties props) {
        if (props.IsPlayer) {
            return new Player();
        }

        if (!string.IsNullOrEmpty(props.Model)) {
            return new ModelObject();
        }

        if (props.DrawOnGround) {
            return new GroundObject();
        }

        return props.Class switch {
            "Wall" => new Wall(1),
            "DoubleWall" => new Wall(2),
            "DoubleWall2" => new Wall(2),
            "TripleWall" => new Wall(3),
            "ConnectedWall" => new ConnectedWall(),
            "CaveWall" => new CaveWall(),
            "Merchant" => new Merchant(props.ObjectType),
            "GuildMerchant" => new GuildMerchant(props),
            "ClosedVaultChest" => new ClosedVaultChest(),
            "Sign" => new Sign(),
            _ => new Entity()
        };
    }

    public void Init(int id, ushort type, ObjectProperties properties) {
        ObjectId = id;
        Type = type;
        Properties = properties;
        
        DepthOffset = Random.Shared.NextSingle() * 0.00002f - 0.00001f;
        Size = Properties.GetSize();
        _normalSize = Math.Max(1, Size);
        Z = Properties.Z;
        Flying = Properties.Flying;
        SetTextureData(ObjectLibrary.TypeToTextureData[type]);
        InitRenderState();
    }

    private void SetTextureData(TextureData textureData) {
        TextureData = textureData;
        CurrentTexture = TextureData.HasAnimationData ? TextureData.AnimatedTextures.FaceRight[0] : TextureData.GetTexture();
        _animator = TextureData.FrameAnimations == null ? null : new FrameAnimator(TextureData.FrameAnimations, CurrentTexture);
        Effect = ParticleEffect.FromProperties(TextureData.Effect, this);
        Effect?.SetEntityPosition(Position);
    }

    protected virtual void InitRenderState() {
        RenderInfo = new EntityVertexInfo(EntityVertexType.GameObject, true);
        RenderState.SetColor(Color.Black);
        
        SetTexture(CurrentTexture, false);

        HpBar = new HpBar();
        EffectIcons = new EffectIcons(this);
    }

    public void SetName(string name) {
        if (Name != name) {
            Name = string.Intern(name);
            OnNameChanged(Name);
        }
    }

    protected virtual void OnNameChanged(string name) { }

    public virtual Color GetDominateColor() => TextureData.DominantColor;
    
    public virtual void SetTexture(AtlasData texture, bool attackFrame) {
        RenderState.SetTexture(texture);
        RenderState.SetScale(EntityTexture.Create(texture, attackFrame).Scale * TextureScale);
    }

    public void UpdateVisibility(in Matrix4 matrix) {
        if (!(Visible = Map.IsChunkVisible(Position) && !CameraTarget.IsReplaced(this))) {
            return;
        }
        
        UpdateDepth(matrix);
    }

    /// <summary> For when the ones that can't be seen don't exist in the first place, like in the map editor </summary>
    public void Show(in Matrix4 matrix) {
        Visible = true;
        UpdateDepth(matrix);
    }

    public virtual void UpdateDepth(in Matrix4 matrix) {
        Vector3.TransformPerspective(new Vector3(Position.X, Position.Y, 0), matrix, out var pos);
        RenderInfo.SortId = (Properties.DrawUnder ? UnderDepth + 0.05f * pos.Y : 0.5f + 0.4f * pos.Y) + DepthOffset;
    }
    
    public virtual void DrawShadow() {
        if (Size <= 0 || Properties.ShadowSize <= 0 || !CurrentTexture.HasArea) {
            return;
        }

        const float scale = 1.0f; // base size of shadow compared to an 8 width sprite (does not scale with texture size)
        
        var width = scale * Camera.EntityScale * (Size / DefaultScale) * (Properties.ShadowSize / DefaultScale);
        Render.DrawShadow(new ShadowData(RenderState.Position.Xy, width, Color.RGB(Properties.ShadowColor)));
    }
    
    public Vector3 GetScreenPosOffset() => new(CameraOffset, 0);

    protected virtual int GetSinkLevel() => 0;
    
    private int GetSinkPixels() {
        if (Tile == null) {
            return 0;
        }

        var sink = Tile.Sink + GetSinkLevel();
        if (sink <= 0 || Flying || Tile.OccupiedObject is { Properties.ProtectFromSink: true }) {
            return 0;
        }

        return sink;
    }
    
    private float GetSink(float scale) {
        var height = CurrentTexture.RawH();
        var sink = scale <= 0 || height <= 0 ? 0 : GetSinkPixels() / (5f * scale) / height;
        if (sink <= 0) {
            return 0f;
        }

        return Math.Min(sink + SpriteAtlasData.Padding / height, 1);
    }

    protected void DrawEntity(List<EntityVertexData> targets, double time) {
        var scale = Size / DefaultScale;
        HeightOffset = RenderState.GetHeightOffset(-0.5f, scale);
        
        RenderState.SetPosition(new Vector3(Position, Z) + GetScreenPosOffset());
        RenderState.SetSink(GetSink(scale * TextureScale));
        RenderState.SetRotation(new Vector4(MathF.Sin(-Rotation), MathF.Cos(-Rotation), scale, Flipped ? 1f : -1f));
        RenderState.SetInfo(RenderInfo);
        RenderState.SetFlash(GetFlashColor(time));
        
        targets.Add(Map.LocalPlayer?.HasConditionEffect(ConditionEffect.Hallucinating) == true ? GetHallucination() : RenderState);
    }

    // Everything has a random look, each one keeps the same until it leaves
    private EntityVertexData GetHallucination() {
        if (!_hallucination.HasArea) {
            _hallucination = Main.Atlas.GetAtlasData(HallucinationSprites, Random.Shared.Next(HallucinationCount));
        }

        if (!_hallucination.HasArea) {
            return RenderState;
        }

        const float padding = SpriteAtlasData.Padding * 2;
        var scale = Math.Min((CurrentTexture.RawH() - padding) / (_hallucination.RawH() - padding), MaxHallucinationScale);
        var state = RenderState;
        state.SetTexture(_hallucination);
        state.SetScale(EntityTexture.Create(_hallucination, false).Scale * scale);
        state.SetMask(new AtlasData());
        return state;
    }

    protected bool AreBarsShown() => Settings.ShownBars.Value switch {
        BarFilter.None => false,
        BarFilter.Enemies => Properties.IsEnemy,
        BarFilter.SelfAndEnemies => Properties.IsEnemy || this == Map.LocalPlayer,
        BarFilter.Self => this == Map.LocalPlayer,
        BarFilter.Players => Properties.IsPlayer,
        _ => true
    };

    private bool IsHpBarShown() {
        if (!AreBarsShown() || MaxHp == 0 || Properties.IsInvincible || HasConditionEffect(ConditionEffect.Invincible)) {
            return false;
        }

        return Properties.IsPlayer || Properties.IsEnemy && !HasConditionEffect(ConditionEffect.Invulnerable);
    }

    protected virtual void DrawEntityComponents(List<EntityVertexData> targets, double time, ref float heightOffset) {
        if (IsHpBarShown()) {
            HpBar.SetFill(Math.Clamp(1f * Hp / MaxHp, 0f, 1f));
            HpBar.Draw(RenderState.Position, (Vector2)RenderInfo, heightOffset, targets, time);
            heightOffset += HpBar.Height;
        }
        
        EffectIcons.Draw(RenderState.Position, (Vector2)RenderInfo, HeightOffset, targets, time);
    }

    public virtual void Draw(List<EntityVertexData> targets, double time) {
        DrawEntity(targets, time);
        
        var offset = SpriteBottom + BarOffset;
        if (Settings.ShowEntityNames && AccountData.HasAdminRank && !Map.IsEditing) {
            DrawLabel(string.IsNullOrEmpty(Name) ? Properties.DisplayName : Name, targets, time, ref offset);
        } else if (Properties.ShowName && !string.IsNullOrEmpty(Name) && Name != Properties.ObjectId) { // the id is what the server sends when it doesn't have one
            DrawLabel(Name, targets, time, ref offset);
        }

        if (Properties.Static && !Properties.IsEnemy) {
            return;
        }

        DrawEntityComponents(targets, time, ref offset);
    }

    private void DrawLabel(string text, List<EntityVertexData> targets, double time, ref float heightOffset) {
        if (_label == null) {
            _label = new NameTag(text, 0xFFFFFF);
        } else if (text != _labelText) {
            _label.SetName(text);
        }

        _labelText = text;
        _label.Draw(RenderState.Position, RenderInfo.SortIdAlpha, heightOffset, targets, time);
        heightOffset += _label.Height;
    }
    
    
    
    
    
    
    

    public void SetPos(float x, float y) {
        Position.X = x;
        Position.Y = y;

        Rotation = Properties.Rotation;
        Effect?.SetEntityPosition(Position);
    }

    public bool HasConditionEffect(ConditionEffect effect) => EffectBuckets.HasConditionEffect(effect);


    // Nothing can be done to these, projectiles go through them. That includes everything summoned by abilities
    public bool IsUntouchable => HasConditionEffect(ConditionEffect.Invincible) || HasConditionEffect(ConditionEffect.Stasis) || HasConditionEffect(ConditionEffect.Paused);

    private bool IsFrozen => HasConditionEffect(ConditionEffect.Stasis) || HasConditionEffect(ConditionEffect.Paused) || HasConditionEffect(ConditionEffect.Petrify);

    public FlashDescription Flash;
    
    public void SetFlash(uint color, float periodSeconds, int repeats) => Flash = new FlashDescription(Main.GetTime(), color, periodSeconds, repeats);
    
    protected virtual uint GetFlashColor(double time) {
        /*if (Flash is not { } flash) {
            return 0;
        }

        if (flash.DoneAt(time)) {
            Flash = null;
            return 0;
        }*/

        if (IsFrozen) {
            return FrozenColor;
        }

        return HasConditionEffect(ConditionEffect.Curse) ? CursedColor : Flash.Pack(time);
    }

    private void SetMoved() {
        if (HasMoved) {
            return;
        }

        HasMoved = true;
        Map.EntityStorage.MakeDynamic(this);
    }

    /// <returns> Whether it's moving </returns>
    private bool UpdatePosition() {
        if (this == CameraTarget.Controlled) { // the server moves it to where our player is, there's no need to wait for that
            if (Properties.Static) {
                SetMoved();
            }

            MovementVector = Map.LocalPlayer.MovementVector;
            MoveTo(Map.LocalPlayer.X, Map.LocalPlayer.Y);
            return MovementVector != Vector2.Zero;
        }

        if (Vector2.DistanceSquared(Position, _glide.To) <= 0.0001f) {
            MovementVector = Vector2.Zero;
            return false;
        }

        var position = _glide.GetPosition(PlayerTimeline.Time);
        MoveTo(position.X, position.Y);
        return true;
    }

    public virtual bool Update(double time, double dt) {
        var moving = UpdatePosition();
        var whileMoving = Properties.WhileMoving;
        if (whileMoving != null) {
            Z = moving ? whileMoving.Z : Properties.Z;
            Flying = moving ? whileMoving.Flying : Properties.Flying;
        }

        if (TextureData.HasAnimationData) {
            AnimateCharacter(time);
        } else if (_animator != null && Visible && _animator.Update(time)) {
            CurrentTexture = _animator.Texture;
            SetTexture(CurrentTexture, false);
        }

        foreach (var (key, value) in MultiHitUsed) {
            if (value < time) {
                MultiHitUsed.Remove(key);
            }
        }

        if (Effect?.Update(time, dt) == false) { // some only happen once
            Effect = null;
        }

        //SetDrawPosition(Position.X, Position.Y, Z);
        return true;
    }

    /*public void UpdateVisibilityOld(ref Matrix4 matrix) {
        /*var dx = Position.X - Camera.Position.X;
        var dy = Position.Y + Camera.Position.Y;
        var distanceSquared = dx * dx + dy * dy;
        const int playerSightRadiusSquared = Map.TileRenderDistance * Map.TileRenderDistance;
        Visible = distanceSquared <= playerSightRadiusSquared;/
        Visible = true;
        
        var sort = Vector3.TransformPerspective(new Vector3(Position.X, Position.Y, 0), matrix).Y;
        SetDepth(0.5f + 0.4f * sort + DepthOffset);
    }*/

    public bool MoveTo(float x, float y) {
        var tile = Map.LookupTile((int)x, (int)y);

        if (tile == null) {
            return false;
        }
        
        Position.X = x;
        Position.Y = y;

        if (Properties.Static) {
            UpdateOccupiedTile(tile);
        }

        Tile = tile;

        return true;
    }

    // Same as World.MoveStatic on the server. The one we control can't be in our own way
    private void UpdateOccupiedTile(MapTile tile) {
        var occupies = this != CameraTarget.Controlled && (!HasMoved || tile.OccupiedObject == null || tile.OccupiedObject == this);
        if (Tile?.OccupiedObject == this && (tile != Tile || !occupies)) {
            Tile.OccupiedObject = null;
        }

        if (occupies && tile.OccupiedObject != this) {
            tile.OccupiedObject = this;
        }
    }

    public void OnTickPosition(Vector2 position) {
        if (this == Map.LocalPlayer) {
            return;
        }

        if (Properties.Static && Vector2.DistanceSquared(position, _glide.To) > 0.0001f) {
            SetMoved();
        }

        var time = PlayerTimeline.Now;
        if (time > _glide.StartTime) { // more than one tick can be handled at the same time
            _lastGlide = _glide;
            _glide = new Glide(_glide.GetPosition(time), position, time);
        } else {
            _glide = _glide with { To = position };
        }

        MovementVector = (_glide.To - _glide.From) / TickMs;
    }

    /// <summary> Where it is at some point of the <see cref="PlayerTimeline"/>, <see cref="Position"/> is only from the last frame. It can't be older than the previous tick </summary>
    public Vector2 GetShownPosition(int time) => this == CameraTarget.Controlled ? Map.LocalPlayer.Position : time >= _glide.StartTime ? _glide.GetPosition(time) : _lastGlide.GetPosition(time);

    private void SetItemType(int slot, int type) {
        if (type == (Equipment[slot]?.ObjectType ?? -1)) {
            return;
        }

        var item = type == -1 ? null : ObjectLibrary.GetItem((ushort)type);
        if (item == null && type != -1) {
            Logger.Log(LogLevel.Warning, $"Unknown item type: 0x{type:x4}");
        }

        // The server doesn't send the data again when it's the same as the previous item's
        Equipment[slot] = item == null ? null : ItemData.Apply(item, _itemDatas[slot]);
    }

    private void SetItemData(int slot, string data) {
        if (data == _itemDatas[slot]) {
            return;
        }

        _itemDatas[slot] = data;
        if (Equipment[slot] != null) {
            Equipment[slot] = ItemData.Apply(ObjectLibrary.TypeToItem[Equipment[slot].ObjectType], data);
        }
    }

    public virtual void UpdateStats(StatData[] statData, int offset, int count) {
        for (var i = 0; i < count; i++) {
            var stat = statData[offset + i];
            switch (stat.Type) {
                case StatsType.MaximumHp:
                    MaxHp = stat.Value;
                    break;
                case StatsType.Hp:
                    Hp = stat.Value;
                    break;
                case StatsType.Defense:
                    Defense = stat.Value;
                    break;
                case StatsType.Size:
                    Size = stat.Value;
                    break;
                case StatsType.Level:
                    Level = stat.Value;
                    break;
                case >= StatsType.Inventory0 and <= StatsType.Inventory11:
                    SetItemType(stat.Type - StatsType.Inventory0, stat.Value);
                    break;
                case StatsType.Condition1:
                    EffectBuckets.SetBucket(0, stat.Value);
                    RenderInfo.Alpha = HasConditionEffect(ConditionEffect.Invisible) ? InvisibleAlpha : 1f;
                    break;
                case StatsType.Condition2:
                    EffectBuckets.SetBucket(1, stat.Value);
                    break;
                case StatsType.Connect:
                    ConnectType = stat.Value;
                    break;
                case StatsType.Name:
                    SetName(stat.Text);
                    break;
                case StatsType.Texture1:
                    if (stat.Value == Texture1Id) {
                        break;
                    }

                    Texture1Id = stat.Value;
                    // TexturingCache = new Dict;
                    // Portrait = null;
                    break;
                case StatsType.Texture2:
                    if (stat.Value == Texture2Id) {
                        break;
                    }

                    Texture2Id = stat.Value;
                    // TexturingCache = new Dict;
                    // Portrait = null;
                    break;
                case StatsType.Glow:
                    GlowColor = stat.Value;
                    RenderState.SetColor(Color.RGB((uint)GlowColor)); // 0 = black, the default
                    break;
                case StatsType.AltTextureIndex:
                    SetAltTexture(stat.Value);
                    break;
                case >= StatsType.BackPack0 and <= StatsType.BackPack7:
                    SetItemType(BackpackSlot + (stat.Type - StatsType.BackPack0), stat.Value);
                    break;
                case >= StatsType.InventoryData0 and <= StatsType.InventoryData19: // includes the backpack
                    SetItemData(stat.Type - StatsType.InventoryData0, stat.Text);
                    break;
                case StatsType.HasBackpack:
                    //todo
                    break;
                case StatsType.AccountId when Properties.Container:
                    OwnerAccountId = stat.Value;
                    break;
                case StatsType.PortalUsable:
                    PortalUsable = stat.Value != 0;
                    break;
            }
        }
    }

    public virtual void Reset() {
        ObjectId = 0;

        Position.X = 0;
        Position.Y = 0;
        Z = 0;

        MovementVector.X = 0;
        MovementVector.Y = 0;

        Tile = null;
    }

    public AtlasData GetTexture() {
        return CurrentTexture;
    }

    public void SetAttack(int containerType, float attackAngle) {
        AttackStart = Main.GameTime.TotalMs;
        AttackAngle = attackAngle;
    }
    
    public virtual AtlasData GetTexture(double time, out bool attackFrame, out bool flipped) {
        const float ZeroLimit = 0.00001f;
        const float NegZeroLimit = -ZeroLimit;
        
        
        var texture = new AtlasData();
        var action = AnimationType.Stand;
        attackFrame = flipped = false;
        
        if (TextureData.HasAnimationData) {
            var idx = 0d;
            if (time < AttackStart + AttackPeriod) {
                attackFrame = true;
                action = AnimationType.Attack;
                idx = (time - AttackStart) % AttackPeriod / AttackPeriod;
                if (!Properties.DontFaceAttacks) {
                    FacingAngle = AttackAngle;
                }
            } else if (MovementVector != Vector2.Zero) {
                var walkPer = 0.5f / (MovementVector.Length * 4);
                walkPer = walkPer + (400 - walkPer % 400);

                if (MovementVector.X > ZeroLimit || MovementVector.X < NegZeroLimit || MovementVector.Y > ZeroLimit || MovementVector.Y < NegZeroLimit) {
                    FacingAngle = MathF.Atan2(MovementVector.Y, MovementVector.X);
                    action = AnimationType.Walk;
                } else {
                    action = AnimationType.Stand;
                }
                
                idx = time % walkPer / walkPer;
            }

            texture = TextureData.AnimatedTextures.TextureFromFacing(FacingAngle, action, (float)idx, out var frame, out flipped);
            attackFrame = frame == TextureHelper.WideFrame;
        }
        return texture;
    }

    // we should move this shit somewhere else too
    public void AnimateCharacter(double time) {
        CurrentTexture = GetTexture(time, out var attackFrame, out Flipped);
        SetTexture(CurrentTexture, attackFrame);
    }

    // 0 = how it normally looks
    private void SetAltTexture(int index) {
        if (index == _altTexture) {
            return;
        }

        _altTexture = index;
        var textureData = ObjectLibrary.TypeToTextureData[Type];
        if (index != 0 && !textureData.GetAltTexture(index, out textureData)) {
            return;
        }

        SetTextureData(textureData);
        SetTexture(CurrentTexture, false);
    }

    public void OnHit() {
        _lastHit = Main.GetTime();
        Audio.PlayEffect(Properties.HitSound);
    }

    /// <summary> The server doesn't always say what died, but whatever disappears right after a hit most likely did </summary>
    public void OnDropped(bool died) {
        died |= Main.GetTime() - _lastHit < DeathSoundTime;
        if (this is Player) { // could also have left
            died = Hp <= 0;
        }

        if (died && IsNearPlayer(DeathSoundDistance)) {
            Audio.PlayEffect(Properties.DeathSound);
            if (Properties.IsEnemy || Properties.IsPlayer) {
                Map.AddParticleEffect(HitEffect.Death(this));
            }

            if (this == Map.GetQuest()) { // the next one is only sent after this
                NotificationLayer.AddQuestComplete(Map.LocalPlayer);
            }
        }
    }

    private bool IsNearPlayer(float distance) => Map.LocalPlayer != null && Vector2.Distance(Position, Map.LocalPlayer.Position) < distance;

    public void OnAddedToMap(Position position) {
        var start = new Vector2(position.X, position.Y);
        _glide = _lastGlide = new Glide(start, start, PlayerTimeline.Now);

        if (!MoveTo(position.X, position.Y)) {
            Logger.Log(LogLevel.Warning, $"Failed to add entity {ObjectId} to map.");
        }

        if (Properties.Loot && IsNearPlayer(LootSoundDistance)) {
            Audio.PlayEffect("loot_appears");
        }

        // Add entity's effect
    }

    public void OnRemovedFromMap() {
        if (Properties.Static && Tile != null) {
            if (Tile.OccupiedObject == this) {
                Tile.OccupiedObject = null;
            }

            Tile = null;
        }

        // Remove entity's effect

        // Remove dmg counter

        // Clear Madness dict

        // Dispose
    }
}