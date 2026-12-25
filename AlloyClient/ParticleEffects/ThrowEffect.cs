using AlloyClient.Game;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Leaves a trail while it flies in an arc </summary>
public class ThrowEffect : ParticleEffect {

    public const int DefaultLifetime = 1500;

    private const float Height = 2f;

    private readonly Vector2 _start;
    private readonly Vector2 _end;
    private readonly uint _color;
    private readonly double _lifetime;

    private double _elapsed;
    private double _nextSpark;

    public ThrowEffect(Vector2 start, Vector2 end, uint color, int lifetime = DefaultLifetime) {
        _start = start;
        _end = end;
        _color = color;
        _lifetime = lifetime;
    }

    public override bool Update(double time, double dt) {
        _elapsed += dt;
        if (_elapsed >= _lifetime) {
            return false;
        }

        if (_elapsed < _nextSpark) {
            return true;
        }

        _nextSpark = _elapsed + SparkInterval;

        var progress = (float)(_elapsed / _lifetime);
        var position = Vector2.Lerp(_start, _end, progress);
        var z = MathF.Sin(progress * MathF.PI) * Height;
        Map.AddParticleEffect(new SparkEffect((int)(100 * (z + 1)), _color, 400, z, Random.Shared.PlusMinus(1f), Random.Shared.PlusMinus(1f), position.X, position.Y));
        return true;
    }
}
