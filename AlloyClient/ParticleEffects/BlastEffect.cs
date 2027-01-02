using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> An explosion with everything from the XML, only happens once. ExplosionComplex over there </summary>
public sealed class BlastEffect(EffectProperties props, Entity target) : MovingParticlesEffect(target) {

    private const float StartZ = 0.2f;
    private const int ReducedDivisor = 6; // these have a lot of particles

    private bool _hasStarted;

    public override bool Update(double time, double dt) {
        if (!_hasStarted) {
            _hasStarted = true;
            var count = Settings.ReducedParticles ? Math.Max(1, props.Amount / ReducedDivisor) : props.Amount;
            for (var i = 0; i < count; i++) {
                var angle = Random.Shared.NextSingle() * MathHelper.TwoPi;
                var speed = Random.Shared.NextSingle(props.MinRadius, props.MaxRadius) / props.Life;
                Add(new Vector3(Target.Position, StartZ), GetRandomColor(props.Color), new MovingParticle {
                    Velocity = new Vector3(MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, 0), Lifetime = props.Life, Size = props.Size / 100
                });
            }
        }

        MoveParticles(dt);
        return !IsEmpty;
    }
}
