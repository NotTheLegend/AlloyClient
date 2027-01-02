using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> A circle or heart made of particles that changes its size, until its time is over </summary>
public sealed class ShapeEffect : ParticleEffect {

    private const float HeartEnd = 0.5f; // when it starts to shrink, in seconds

    private readonly EffectProperties _props;
    private readonly Entity _target;
    private readonly bool _isHeart;
    private readonly ParticleData[] _particles;
    private readonly float[] _offsets; // of the radius, so the lines aren't perfect
    private float _radius;
    private float _timeLeft;
    private float _angle;

    private ShapeEffect(EffectProperties props, Entity target, bool isHeart) {
        _props = props;
        _target = target;
        _isHeart = isHeart;
        _radius = props.MinRadius;
        _timeLeft = props.Life;

        var random = Random.Shared;
        var count = WorldEffects.GetCount(props.Amount);
        _particles = new ParticleData[count];
        _offsets = new float[count];
        for (var i = 0; i < count; i++) {
            var z = isHeart ? 0.4f + MathF.Sin(i * MathHelper.TwoPi / count * 1.5f) * 0.05f : 0.2f + 0.2f * random.NextSingle();
            var color = isHeart ? GetRandomColor(props.Color, props.Color2) : GetRandomColor(props.Color);
            _particles[i] = new ParticleData(new Vector3(0, 0, z), GetColor(color));
            _particles[i].Position.W = isHeart ? 1.4f + 0.4f * random.NextSingle() : 1f + 0.2f * random.NextSingle();
            _offsets[i] = isHeart ? 0.97f + 0.06f * random.NextSingle() : 1f;
        }
    }

    public static ShapeEffect Circle(EffectProperties props, Entity target) => new(props, target, false);

    public static ShapeEffect Heart(EffectProperties props, Entity target) => new(props, target, true);

    public override bool Update(double time, double dt) {
        var delta = (float)(dt / 1000);
        _timeLeft -= delta;
        if (_timeLeft <= 0) {
            return false;
        }

        for (var i = 0; i < _particles.Length; i++) {
            var angle = _angle + i * MathHelper.TwoPi / _particles.Length;
            var point = (_isHeart ? GetHeart(angle) : new Vector2(MathF.Cos(angle), MathF.Sin(angle))) * _radius * _offsets[i];
            _particles[i].Position.X = _target.X + point.X;
            _particles[i].Position.Y = _target.Y + point.Y;
        }

        Map.AddParticles(_particles, _particles.Length);

        if (_isHeart) {
            _angle += delta;
        } else {
            _angle += _props.Speed * (float)(dt / SparkInterval);
        }

        // Circles can shrink past 0, they get bigger again on the other side
        _radius = _isHeart && _timeLeft <= HeartEnd
            ? Math.Max(_radius - 2 * _props.MaxRadius * delta, 0)
            : Math.Min(_radius + _props.Rise * delta, _props.MaxRadius);
        return true;
    }

    private static Vector2 GetHeart(float t) {
        var sin = MathF.Sin(t);
        var y = 13 * MathF.Cos(t) - 5 * MathF.Cos(2 * t) - 2 * MathF.Cos(3 * t) - MathF.Cos(4 * t);
        return new Vector2(sin * sin * sin, -y / 16);
    }
}
