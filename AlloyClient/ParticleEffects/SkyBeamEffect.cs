using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects;

namespace AlloyClient.ParticleEffects;

/// <summary> Particles that fall on an object, faster the closer they are to the middle </summary>
public sealed class SkyBeamEffect(EffectProperties props, Entity target) : MovingParticlesEffect(target) {

    private const double Interval = 30;

    private float _radius = props.MinRadius;

    public override bool Update(double time, double dt) {
        for (var i = GetSpawnCount(dt, Interval); i > 0; i--) {
            var random = Random.Shared;
            var angle = random.NextSingle() * MathHelper.TwoPi;
            var distance = random.NextSingle() * _radius;
            var speed = Math.Max(props.Speed + props.MaxRadius - distance, 0.01f);
            var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
            Add(new Vector3(Target.Position + offset, props.OffsetZ), props.Color, new MovingParticle {
                Velocity = new Vector3(0, 0, -speed), Lifetime = props.OffsetZ / speed, Size = 0.8f + 0.4f * random.NextSingle()
            });
        }

        _radius = Math.Min(_radius + props.Rise * (float)(dt / 1000), props.MaxRadius);
        MoveParticles(dt);
        return true;
    }
}
