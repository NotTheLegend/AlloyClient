using System.Collections.Generic;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Draws a snowflake on the floor, its arms split in two halfway. Only happens once </summary>
public sealed class SnowflakeEffect(EffectProperties props, Entity target) : MovingParticlesEffect(target) {

    private const int Arms = 6;
    private const float SplitAngle = MathF.PI / 3;
    private const int TrailLifetime = 600;

    private readonly List<(Vector3 Position, float Angle, float Speed)> _splits = []; // can't be added while the rest move
    private double _elapsed;
    private double _sinceTrail;
    private uint _color;
    private bool _isTrailFrame;
    private bool _isSplit;
    private bool _splitsNow;

    public override bool Update(double time, double dt) {
        var half = props.Life / 2;
        if (_elapsed == 0) {
            _color = GetRandomColor(props.Color, props.Color2);
            var speed = Random.Shared.NextSingle(props.MinRadius, props.MaxRadius) / props.Life;
            var start = Random.Shared.NextSingle() * MathHelper.TwoPi;
            for (var i = 0; i < Arms; i++) {
                AddArm(new Vector3(Target.Position, 0), start + i * MathHelper.TwoPi / Arms, speed, props.Life);
            }
        }

        _elapsed += dt;
        _sinceTrail += dt;
        _isTrailFrame = _sinceTrail >= SparkInterval;
        if (_isTrailFrame) {
            _sinceTrail %= SparkInterval;
        }

        var wasSplit = _isSplit;
        _isSplit = _elapsed >= half * 1000;
        _splitsNow = _isSplit && !wasSplit;
        MoveParticles(dt);
        foreach (var (position, angle, speed) in _splits) {
            AddArm(position, angle + SplitAngle, speed, half);
            AddArm(position, angle - SplitAngle, speed, half);
        }

        _splits.Clear();
        return !IsEmpty;
    }

    private void AddArm(Vector3 position, float angle, float speed, float lifetime) => Add(position, _color, new MovingParticle {
        Velocity = new Vector3(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, 0), Lifetime = lifetime, Size = props.Size / 100
    });

    protected override bool Steer(ref MovingParticle data, ref ParticleData particle, float delta) {
        if (_isTrailFrame) {
            Map.AddParticleEffect(new SparkEffect(100, _color, TrailLifetime, particle.Position.Z, Random.Shared.PlusMinus(1f), Random.Shared.PlusMinus(1f), particle.Position.X, particle.Position.Y));
        }

        if (_splitsNow) {
            _splits.Add((particle.Position.Xyz, MathF.Atan2(data.Velocity.Y, data.Velocity.X), data.Velocity.Xy.Length));
        }

        return true;
    }
}
