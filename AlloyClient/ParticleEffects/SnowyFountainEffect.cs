using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Like the other fountains, but with snowflakes that float around </summary>
public sealed class SnowyFountainEffect(EffectProperties props, Entity target) : MovingParticlesEffect(target) {

    private const double Interval = 100;
    private const float StartZ = 0.75f;
    private const float Speed = 0.8f;
    private const float Rise = 2f;
    private const float Gravity = 1.6f;
    private const float Jitter = 0.05f * 60; // tiles per second
    private const float MaxLifetime = 5f; // they always reach the floor before

    public override bool Update(double time, double dt) {
        for (var i = GetSpawnCount(dt, Interval); i > 0; i--) {
            var angle = Random.Shared.NextSingle() * MathHelper.TwoPi;
            Add(new Vector3(Target.Position, StartZ), props.Color, new MovingParticle {
                Velocity = new Vector3(MathF.Cos(angle) * Speed, MathF.Sin(angle) * Speed, Rise), Lifetime = MaxLifetime, Size = 1f
            });
        }

        MoveParticles(dt);
        return true;
    }

    protected override bool Steer(ref MovingParticle data, ref ParticleData particle, float delta) {
        data.Velocity.Z -= Gravity * delta;
        particle.Position.X += Random.Shared.PlusMinus(Jitter * delta);
        particle.Position.Y += Random.Shared.PlusMinus(Jitter * delta);
        return particle.Position.Z > 0;
    }
}
