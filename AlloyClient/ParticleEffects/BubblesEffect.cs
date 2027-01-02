using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Objects;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Small bubbles that go up, for vents and anything else that boils </summary>
public sealed class BubblesEffect : MovingParticlesEffect {

    private const uint VentColor = 0x26CAFF;
    private const double VentInterval = 50;
    private const double MinInterval = 20;
    private const float Radius = 0.4f;
    private const float MaxZ = 1f;

    private readonly EffectProperties _props; // null for vents
    private readonly double _interval;

    private BubblesEffect(Entity target, EffectProperties props, double interval) : base(target) {
        _props = props;
        _interval = interval;
    }

    public static BubblesEffect Vent(Entity target) => new(target, null, VentInterval);

    public static BubblesEffect Bubbles(EffectProperties props, Entity target) => new(target, props, Math.Max((1 - props.Rate) * 400, MinInterval));

    public override bool Update(double time, double dt) {
        for (var i = GetSpawnCount(dt, _interval); i > 0; i--) {
            AddBubble();
        }

        MoveParticles(dt);
        return true;
    }

    private void AddBubble() {
        var random = Random.Shared;
        var angle = random.NextSingle() * MathHelper.TwoPi;
        var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (random.NextSingle() * Radius);
        var rise = random.Next(1, 3) + 0f;
        var lifetime = MaxZ / rise;
        var drift = Vector2.Zero;
        if (_props != null) {
            rise = Math.Max((_props.Speed - _props.Speed * random.NextSingle() * (1 - _props.SpeedVariance)) * 10, 0.01f);
            lifetime = Math.Min(MaxZ / rise, _props.Life * (1 - random.NextSingle() * (1 - _props.LifeVariance)));
            drift = new Vector2(random.PlusMinus(_props.Spread), random.PlusMinus(_props.Spread)) * 2.5f;
        }

        Add(new Vector3(Target.Position + offset, 0), _props?.Color ?? VentColor, new MovingParticle {
            Velocity = new Vector3(drift.X, drift.Y, rise), Lifetime = lifetime, Size = 0.75f + 0.5f * random.NextSingle()
        });
    }
}
