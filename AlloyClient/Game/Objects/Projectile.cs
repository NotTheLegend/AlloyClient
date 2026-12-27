using AlloyClient.Assets.Libraries;
using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Objects.ProjectilePaths;
using AlloyClient.Game.Objects.Util;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.ParticleEffects;
using AlloyClient.Data;
using AlloyClient.Rendering;
using AlloyClient.Ui.Character;
using AlloyClient.Utils;
using Alloy.Engine;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public readonly struct ProjectileKey(int entityId, uint id) {
    public readonly ulong Key = ((ulong)entityId << 32) | id;
    public int EntityId => (int)(Key >> 32);
    public uint Id => (uint)Key;
}

public sealed class Projectile : IResettable { // TODO: make struct

    private const double HitTestDelayMs = 16;
    private const float MinDamageMult = 0.15f; // defense can't block more than the rest
    private const float CurseDamageMult = 1.25f;
    private const int ExposedDefense = 20;
    private const float ShadowScale = 0.7f; // base size of shadow compared to a 8 width sprite (does not scale with texture size)
    
    // TODO: do something about proj paths
    public ProjectilePath Path;
    private Vector2 _startPosition;
    
    
    /*===== new fields =======*/
    private ProjectileKey _key; // readonly
    private int _damage; // readonly
    private bool _damagePlayers; // readonly
    private bool _reportHits; // readonly
    private bool _showDamage; // readonly
    private EntityTexture _texture; // readonly
    private uint _color; // readonly
    private float _size; // readonly
    private float _shadowSize; // readonly
    private float _angleCorrection; // readonly
    private float _rotationSpeed; // readonly
    private bool _multiHit; // readonly
    private bool _armorPiercing; // readonly
    private bool _passesCover; // readonly
    private bool _noRotation; // readonly
    private bool _hasTrail; // readonly
    private ParticleTrail _particleTrail; // readonly

    private float _z;
    private float _rotation;
    private float _direction; // stays the same while it's not moving
    private float _elapsed; // double
    private Vector2 _position;

    public void Reset(ushort id, int dmg, float angle, Entity entity, ObjectProperties objDesc, ProjectileProperties projDesc, ProjectilePath path, Vector2 startPos, bool isServerShot = false) {
        Path = path ?? projDesc.Path.Clone();
        Path.SetInfo(new ProjectileInfo() { LifetimeMs = Path.LifetimeMs, ProjId = id, ShootAngle = angle * MathHelper.DegToRad, StartPos = startPos});
        _position = _startPosition = startPos;
        _direction = angle * MathHelper.DegToRad;
        
        /*===== new =====*/
        _key = new ProjectileKey(entity.ObjectId, id);
        _damage = dmg;
        _damagePlayers = entity is not Player;
        _reportHits = entity == Map.LocalPlayer && !isServerShot;
        _showDamage = entity == Map.LocalPlayer || Settings.AllyDamage;
        _texture = EntityTexture.CreateProjectile(GetTexture(objDesc.ObjectType));
        var color = ObjectLibrary.TypeToTextureData[objDesc.ObjectType].DominantColor;
        _color = (uint)(color.R << 16 | color.G << 8 | color.B);
        _size = (projDesc.Size >= 0 ? projDesc.Size : 100) / Entity.DefaultScale; // 0 is invisible
        _shadowSize = ShadowScale * Camera.EntityScale * (objDesc.ShadowSize / Entity.DefaultScale);
        _angleCorrection = objDesc.AngleCorrection * MathHelper.PiOver4;
        _rotationSpeed = objDesc.Rotation;
        _multiHit = projDesc.MultiHit;
        _armorPiercing = projDesc.ArmorPiercing;
        _passesCover = projDesc.PassesCover;
        _noRotation = projDesc.NoRotation;
        _hasTrail = projDesc.HasParticleTrail;
        _particleTrail = projDesc.ParticleTrail;
        _z = GetStartZ(entity, objDesc, startPos);
    }
    
    private static float GetStartZ(Entity owner, ObjectProperties objDesc, Vector2 pos) {
        var tile = Map.LookupTile((int)pos.X, (int)pos.Y);
        if (!objDesc.Flying && tile is { Sink: > 0 }) {
            return tile.OccupiedObject is { Properties.ProtectFromSink: true } ? 0.5f : 0.1f;
        }

        if (owner is Player { SinkLevel: > 0 } player) {
            return 0.5f - 0.4f * (player.SinkLevel / Player.MaxSinkLevel);
        }

        return 0.5f;
    }

    public bool IsInPool { get; set; }

    public void Reset() {
        Path = null;
        
        /* === temp === */
        _elapsed = 0;
    }

    private static AtlasData GetTexture(ushort objType) {
        var textureData = ObjectLibrary.TypeToTextureData[objType];
        return textureData.HasAnimationData ? textureData.AnimatedTextures.FaceRight[0] : textureData.GetTexture();
    }

    public bool Update(in GameTime gameTime) {
        _elapsed += (float)gameTime.ElapsedMs;

        if (_elapsed > Path.LifetimeMs) {
            return false;
        }

        var deltaPos = Path.PositionAt(_elapsed);
        var newPos = _startPosition + deltaPos;
        
        if (_rotationSpeed != 0) {
            _rotation = _elapsed / _rotationSpeed;
        } else if (!_noRotation) {
            var movement = newPos - _position;
            if (movement != Vector2.Zero) {
                _direction = MathF.Atan2(movement.Y, movement.X);
            }

            _rotation = _direction - Settings.CameraAngle + _angleCorrection; // the camera turns the world the other way on screen
        }

        
        return MoveTo(newPos, (float)gameTime.ElapsedMs / 1000);
    }

    public void FixedUpdate(in GameTime gameTime) {
        if (!(Settings.DisableHitChecks && AccountData.HasAdminRank) && HitTest(gameTime.TotalMs)) {
            _elapsed = float.MaxValue;
            return;
        }
        
        if (_hasTrail) {
            Map.AddParticleEffect(new SparkEffect(100, _particleTrail.Color, _particleTrail.LifetimeMs, 0.5f, Random.Shared.PlusMinus(3f), Random.Shared.PlusMinus(3f), _position.X, _position.Y));
            Map.AddParticleEffect(new SparkEffect(100, _particleTrail.Color, _particleTrail.LifetimeMs, 0.5f, Random.Shared.PlusMinus(3f), Random.Shared.PlusMinus(3f), _position.X, _position.Y));
            Map.AddParticleEffect(new SparkEffect(100, _particleTrail.Color, _particleTrail.LifetimeMs, 0.5f, Random.Shared.PlusMinus(3f), Random.Shared.PlusMinus(3f), _position.X, _position.Y));
        }
    }

    public EntityVertexData Draw(in DepthMatrix matrix) {
        var s = MathF.Sin(-_rotation);
        var c = MathF.Cos(-_rotation);
        var jitter = (_key.Key * 0.00001f) % 0.01f;
        var sort = 0.5f + 0.4f * (_position.X * matrix.M12 + _position.Y * matrix.M22 + matrix.M42) + jitter;
        var info = new EntityVertexInfo(EntityVertexType.Projectile, true);
        info.SortId = sort;
        info.Alpha = 1f;
        
        return new EntityVertexData(new Vector3(_position, _z), _texture.UV, _texture.Scale, new Vector4(s, c, _size, -1f), info, Color.Black);
    }

    public ShadowData DrawShadow() => new (_position, _shadowSize, Color.Black);
    
    private bool MoveTo(Vector2 pos, float dt) {
        if (Vector2.Truncate(pos) != Vector2.Truncate(_position)) {
            var tile = Map.LookupTile(pos);
            if (IsBlocked(tile)) {
                if (tile?.OccupiedObject != null) {
                    WorldEffects.Collision(_position, (pos - _position) / dt, _color); // from where it was, the wall would hide them
                }

                return false;
            }
        }
        
        _position = pos;
        return true;
    }

    private bool IsBlocked(MapTile tile) {
        if (tile == null || tile.Type == 0xFF) {
            return true;
        }

        if (tile.OccupiedObject == null) {
            return false;
        }

        var obj = tile.OccupiedObject.Properties;
        return (!obj.IsEnemy || _damagePlayers) && (obj.EnemyOccupySquare || !_passesCover && obj.OccupySquare);
    }
    
    private bool IsPierced(Entity target) => _armorPiercing || target.HasConditionEffect(ConditionEffect.ArmorBroken);

    // What's left after the target's defense and effects, same as the server
    private int GetDamageDealt(Entity target) {
        if (_damage <= 0 || target.HasConditionEffect(ConditionEffect.Invulnerable)) {
            return 0;
        }

        var exposed = target.HasConditionEffect(ConditionEffect.Exposed) ? ExposedDefense : 0;
        int damage;
        if (IsPierced(target)) {
            damage = _damage + exposed;
        } else {
            var defense = target.HasConditionEffect(ConditionEffect.Armored) ? target.Defense * 2 : target.Defense;
            damage = Math.Max((int)(_damage * MinDamageMult), _damage - (defense - exposed));
        }

        return target.HasConditionEffect(ConditionEffect.Curse) ? (int)(damage * CurseDamageMult) : damage;
    }

    private bool HitTest(double time) {
        if (_damagePlayers) {

            var target = EntityUtils.GetClosestPlayer(_position, 0.5f);

            if (target == null || target.MultiHitUsed.ContainsKey(_key)) {
                return false;
            }
            
            Map.AddParticleEffect(new HitEffect(target, 0xFF0000));

            if (target == Map.LocalPlayer) { // the server sends the damage
                var hit = PlayerHit.CreatePacket();
                hit.BulletId = (ushort)_key.Id;
                hit.ObjectId = _key.EntityId;
            
                Client.QueuePacket(hit);
            } else if (Settings.AllyDamage) {
                NotificationLayer.AddDamage(target, _damage, IsPierced(target));
                target.OnHit();
            }
            
            if (!_multiHit) {
                return true;
            }

            target.MultiHitUsed.Add(_key, time + Path.LifetimeMs);
            return false;
        }

        var enemy = EntityUtils.GetClosestEnemy(_position, 0.5f);

        if (enemy == null || enemy.MultiHitUsed.ContainsKey(_key)) {
            return false;
        }

        Map.AddParticleEffect(new HitEffect(enemy, 0xFF0000));
        if (_showDamage) {
            if (GetDamageDealt(enemy) is > 0 and var damage) {
                NotificationLayer.AddDamage(enemy, damage, IsPierced(enemy));
            }
            enemy.OnHit();
        }

        if (_reportHits) {
            var hit = EnemyHit.CreatePacket();
            hit.BulletId = (ushort)_key.Id;
            hit.TargetId = enemy.ObjectId;

            Client.QueuePacket(hit);
        }
        
        if (!_multiHit) {
            return true;
        }

        enemy.MultiHitUsed.Add(_key, time + Path.LifetimeMs);
        return false;
    }
}