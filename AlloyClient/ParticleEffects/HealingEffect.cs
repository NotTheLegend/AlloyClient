using AlloyClient.Game;
using AlloyClient.Game.Objects;

namespace AlloyClient.ParticleEffects;

/// <summary> Something that never stops healing </summary>
public sealed class HealingEffect(Entity target) : ParticleEffect {

    private const double Interval = 500;
    private const uint HealColor = 0xFFFFFF;

    private double _untilNext;

    public override bool Update(double time, double dt) {
        _untilNext -= dt;
        if (_untilNext <= 0) {
            _untilNext = Interval;
            Map.AddParticleEffect(RisingEffect.Heal(target, HealColor, 1));
        }

        return true;
    }
}
