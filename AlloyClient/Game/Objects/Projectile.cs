using AlloyClient.Game.Objects.ProjectilePaths;
using AlloyClient.Game.Objects.Util;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.ParticleEffects;
using AlloyClient.Data;
using AlloyClient.Rendering;
using AlloyClient.Ui.Character;
using AlloyClient.Utils;
using Alloy.Engine;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.Game.Objects;

public readonly struct ProjectileKey(int entityId, uint id) {
    public readonly ulong Key = ((ulong)entityId << 32) | id;
    public int EntityId => (int)(Key >> 32);
    public uint Id => (uint)Key;
}

public sealed class Projectile : IResettable { // TODO: make struct

    private const float MinDamageMult = 0.15f; // defense can't block more than the rest
    private const float CurseDamageMult = 1.25f;
    private const int ExposedDefense = 20;
    private const int StepMs = 16; // same as the server
    private const float HitDistance = 0.5f;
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
    private Color _shadowColor; // readonly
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

    // Only for the ones that damage players. What they hit is checked in steps, _position is just where they're drawn
    private int _startTime; // from the PlayerTimeline
    private int _steps;
    private Vector2 _stepPosition;
    private Vector2? _playerPosition; // of ours, on the last step
    private bool _hasHitPlayer;
    private bool _isOver;

    public void Reset(ushort id, int dmg, float angle, Entity entity, ObjectProperties objDesc, ProjectileProperties projDesc, ProjectilePath path, Vector2 startPos) {
        Path = path ?? projDesc.Path.Clone();
        Path.SetInfo(new ProjectileInfo() { LifetimeMs = Path.LifetimeMs, ProjId = id, ShootAngle = angle * MathHelper.DegToRad, StartPos = startPos});
        _position = _startPosition = startPos;
        _direction = angle * MathHelper.DegToRad;
        
        /*===== new =====*/
        _key = new ProjectileKey(entity.ObjectId, id);
        _damage = dmg;
        _damagePlayers = entity is not Player;
        _reportHits = entity == Map.LocalPlayer;
        _showDamage = entity == Map.LocalPlayer || Settings.AllyDamage;
        _texture = EntityTexture.CreateProjectile(GetTexture(objDesc.ObjectType));
        var color = ObjectLibrary.TypeToTextureData[objDesc.ObjectType].DominantColor;
        _color = (uint)(color.R << 16 | color.G << 8 | color.B);
        _size = (projDesc.Size >= 0 ? projDesc.Size : 100) / Entity.DefaultScale; // 0 is invisible
        _shadowSize = ShadowScale * Camera.EntityScale * (objDesc.ShadowSize / Entity.DefaultScale);
        _shadowColor = Color.RGB(objDesc.ShadowColor);
        _angleCorrection = objDesc.AngleCorrection * MathHelper.PiOver4;
        _rotationSpeed = objDesc.Rotation;
        _multiHit = projDesc.MultiHit;
        _armorPiercing = projDesc.ArmorPiercing;
        _passesCover = projDesc.PassesCover;
        _noRotation = projDesc.NoRotation;
        _hasTrail = projDesc.HasParticleTrail;
        _particleTrail = projDesc.ParticleTrail;
        _z = GetStartZ(entity, objDesc, startPos);
        _startTime = PlayerTimeline.Now;
        _steps = 0;
        _stepPosition = startPos + Path.PositionAt(0); // some paths don't start at the center
        _playerPosition = null;
        _hasHitPlayer = false;
        _isOver = false;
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
        if (_isOver) {
            return false;
        }

        _elapsed = _damagePlayers ? (float)(PlayerTimeline.Time - _startTime) : _elapsed + (float)gameTime.ElapsedMs;

        if (_elapsed > Path.LifetimeMs) {
            return _damagePlayers; // these can still have steps left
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

        if (_damagePlayers) {
            if (IsSameTile(newPos, _position) || !IsBlocked(Map.LookupTile(newPos))) { // otherwise the next step ends it
                _position = newPos;
            }

            return true;
        }
        
        return MoveTo(newPos, (float)gameTime.ElapsedMs / 1000);
    }

    /// <summary>
    /// Checks everything that a shot from an enemy goes through between two positions of our player. The server repeats this to
    /// know what hit us, so it has to do the same as PlayerTimeline.AdvanceShot over there
    /// </summary>
    public void Advance(TimedPosition from, TimedPosition to) {
        if (!_damagePlayers) {
            return;
        }

        var lastPlayerPosition = _playerPosition ?? TimedPosition.Lerp(from, to, _startTime);
        while (!_isOver) {
            var elapsed = (_steps + 1) * StepMs;
            var time = _startTime + elapsed;
            if (time > to.Time) {
                break;
            }

            var position = _startPosition + Path.PositionAt(elapsed);
            if (elapsed > Path.LifetimeMs || HitsObstacle(position)) {
                _isOver = true;
                break;
            }

            var playerPosition = TimedPosition.Lerp(from, to, time);
            if (!(Settings.DisableHitChecks && AccountData.HasAdminRank)) {
                if (!_hasHitPlayer && !Map.LocalPlayer.IsUntouchable && GetClosestDistance(_stepPosition - lastPlayerPosition, position - playerPosition) <= HitDistance) {
                    HitLocalPlayer();
                } else {
                    HitAlly(position, time);
                }
            }

            _steps++;
            _stepPosition = position;
            lastPlayerPosition = playerPosition;
        }

        _playerPosition = lastPlayerPosition;
    }

    /// <summary> Our player didn't go through everything in-between </summary>
    public void OnPlayerTeleport(Vector2 position) => _playerPosition = position;

    /// <summary> From the origin to anywhere between both positions, fast shots would skip over the player otherwise </summary>
    private static float GetClosestDistance(Vector2 from, Vector2 to) {
        var path = to - from;
        var lengthSquared = path.LengthSquared;
        var progress = lengthSquared == 0 ? 0 : Math.Clamp(-Vector2.Dot(from, path) / lengthSquared, 0f, 1f);
        return (from + path * progress).Length;
    }

    private bool HitsObstacle(Vector2 position) {
        if (IsSameTile(position, _stepPosition)) {
            return false;
        }

        var tile = Map.LookupTile(position);
        if (!IsBlocked(tile)) {
            return false;
        }

        if (tile?.OccupiedObject != null) {
            WorldEffects.Collision(_stepPosition, (position - _stepPosition) / (StepMs / 1000f), _color); // from where it was, the wall would hide them
        }

        return true;
    }

    private void HitLocalPlayer() {
        _hasHitPlayer = true;
        _isOver = !_multiHit;
        Map.AddParticleEffect(HitEffect.Hit(Map.LocalPlayer, GetVelocity(_steps * StepMs)));
        PlayerTimeline.OnPlayerHit(_key.EntityId, (ushort)_key.Id);
        if (GetDamageDealt(Map.LocalPlayer) is > 0 and var damage) { // the server only sends the damage of everything else
            NotificationLayer.AddDamage(Map.LocalPlayer, damage, IsPierced(Map.LocalPlayer));
            Map.LocalPlayer.OnHit();
        }
    }

    private void HitAlly(Vector2 position, int time) {
        var ally = EntityUtils.GetClosestAlly(position, HitDistance, time);
        if (ally == null || ally.MultiHitUsed.ContainsKey(_key)) {
            return;
        }

        Map.AddParticleEffect(HitEffect.Hit(ally, GetVelocity(_steps * StepMs)));
        if (Settings.AllyDamage) {
            NotificationLayer.AddDamage(ally, _damage, IsPierced(ally));
            ally.OnHit();
        }

        if (_multiHit) {
            ally.MultiHitUsed.Add(_key, Main.GetTime() + Path.LifetimeMs);
        } else {
            _isOver = true;
        }
    }

    public void FixedUpdate(in GameTime gameTime) {
        if (!_damagePlayers && !(Settings.DisableHitChecks && AccountData.HasAdminRank) && HitTest(gameTime.TotalMs)) {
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

    public ShadowData DrawShadow() => new (_position, _shadowSize, _shadowColor);
    
    private static bool IsSameTile(Vector2 a, Vector2 b) => Vector2.Truncate(a) == Vector2.Truncate(b);

    private bool MoveTo(Vector2 pos, float dt) {
        if (!IsSameTile(pos, _position)) {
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
    
    private Vector2 GetVelocity(float elapsed) => (Path.PositionAt(elapsed + StepMs) - Path.PositionAt(elapsed)) / (StepMs / 1000f);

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

    // For shots from players
    private bool HitTest(double time) {
        var enemy = EntityUtils.GetClosestEnemy(_position, 0.5f);

        if (enemy == null || enemy.MultiHitUsed.ContainsKey(_key)) {
            return false;
        }

        Map.AddParticleEffect(HitEffect.Hit(enemy, GetVelocity(_elapsed)));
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