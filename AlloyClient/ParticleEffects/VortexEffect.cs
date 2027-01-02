using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Particles that get pulled into the middle of an object, spinning around it </summary>
public sealed class VortexEffect(EffectProperties props, Entity target) : MovingParticlesEffect(target) {

    private const double Interval = 50;
    private const float Radius = 6f;
    private const float Pull = 4 * 0.6f; // tiles per second
    private const float Fall = 0.5f * 0.6f;
    private const float SpinAngle = MathF.PI / 3; // from the direction of the center
    private const float Growth = 2f; // of the size, per second

    public override bool Update(double time, double dt) {
        for (var i = GetSpawnCount(dt, Interval); i > 0; i--) {
            var random = Random.Shared;
            var angle = random.NextSingle() * MathHelper.TwoPi;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var spin = angle + MathF.PI - SpinAngle;
            var speed = (2.5f + 0.5f * random.NextSingle()) * 0.6f;

            // What it has here is only the spin, the pull changes with its position
            Add(new Vector3(Target.Position + direction * Radius, 1f), props.Color, new MovingParticle {
                Velocity = new Vector3(MathF.Cos(spin) * speed, MathF.Sin(spin) * speed, -Fall), Lifetime = 1 / Fall, Size = random.NextSingle(0.7f, 1.1f)
            });
        }

        MoveParticles(dt);
        return true;
    }

    protected override bool Steer(ref MovingParticle data, ref ParticleData particle, float delta) {
        var toCenter = Target.Position - particle.Position.Xy;
        var distance = toCenter.Length;
        if (distance > 0) {
            var step = toCenter / distance * Math.Min(Pull * delta, distance);
            particle.Position.X += step.X;
            particle.Position.Y += step.Y;
        }

        particle.Position.W = Math.Min((data.Lifetime - data.TimeLeft) * Growth, data.Size);
        return true;
    }
}
