using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> A cloud that spreads out from an object, walls stop it </summary>
public sealed class GasEffect(EffectProperties props, Entity target) : MovingParticlesEffect(target) {

    private const float StartZ = 0.75f;

    public override bool Update(double time, double dt) {
        for (var i = GetSpawnCount(dt, SparkInterval / props.Rate); i > 0; i--) {
            var random = Random.Shared;
            var angle = random.NextSingle() * MathHelper.TwoPi;
            var speed = props.Speed - props.Speed * random.NextSingle() * (1 - props.SpeedVariance);
            Add(new Vector3(Target.Position, StartZ), props.Color, new MovingParticle {
                Velocity = new Vector3(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, 0),
                Lifetime = props.Life * (1 - random.NextSingle() * props.LifeVariance),
                Size = (random.NextSingle() + 0.3f) * 2
            });
        }

        MoveParticles(dt);
        return true;
    }

    protected override bool Steer(ref MovingParticle data, ref ParticleData particle, float delta) {
        var jitter = props.Spread * delta;
        particle.Position.X += Random.Shared.PlusMinus(jitter);
        particle.Position.Y += Random.Shared.PlusMinus(jitter);
        particle.Position.W = data.Size * data.TimeLeft / data.Lifetime;

        var tile = Map.LookupTile(particle.Position.Xy);
        return tile != null && (tile.OccupiedObject == null || tile.OccupiedObject == Target);
    }
}
