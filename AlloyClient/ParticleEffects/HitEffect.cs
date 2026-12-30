using AlloyClient.Game.Objects;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Blood, or whatever else something is made of. BloodColor and BloodProb in the XML say how it looks </summary>
public sealed class HitEffect : MovingParticlesEffect {

    private const int HitParticles = 10;
    private const int DeathParticles = 30;
    private const float Bounce = 0.13f; // of the shot's speed
    private const float HitSpread = 1.6f; // tiles per second
    private const float DeathSpread = 4f;

    private HitEffect(Entity entity, Vector2 velocity, float spread, int count) : base(entity, count) {
        var random = Random.Shared;
        var color = entity.GetDominateColor();
        var bodyColor = (uint)(color.R << 16 | color.G << 8 | color.B);
        for (var i = 0; i < count; i++) {
            var isBlood = color.A == 0 || random.NextSingle() < entity.Properties.BloodProb;
            Add(new Vector3(entity.Position, 0.5f), GetRandomColor(isBlood ? entity.Properties.BloodColor : bodyColor), new MovingParticle {
                Velocity = new Vector3(velocity.X + random.PlusMinus(spread), velocity.Y + random.PlusMinus(spread), 0),
                Lifetime = random.NextSingle(0.2f, 0.3f),
                Size = 1f
            });
        }
    }

    /// <param name="velocity"> Of the shot, in tiles per second </param>
    public static HitEffect Hit(Entity entity, Vector2 velocity) => new(entity, velocity * -Bounce, HitSpread, WorldEffects.GetCount(HitParticles));

    public static HitEffect Death(Entity entity) => new(entity, Vector2.Zero, DeathSpread, WorldEffects.GetCount(DeathParticles));

    public override bool Update(double time, double dt) {
        MoveParticles(dt);
        return !IsEmpty;
    }
}
