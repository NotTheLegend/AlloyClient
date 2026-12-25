using AlloyClient.Game;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> A few particles that swing from one side to the other on their way to the end </summary>
public class StreamEffect : ParticleEffect {

    private const float Z = 1.85f;
    private const float Swing = 0.25f;

    private struct StreamParticle {
        public double Lifetime;
        public float Period;
    }

    private readonly Vector2 _start;
    private readonly Vector2 _end;
    private readonly Vector2 _side;
    private readonly StreamParticle[] _data;
    private readonly ParticleData[] _particles;
    private int _count;
    private double _elapsed;

    public StreamEffect(Vector2 start, Vector2 end, uint color) {
        _start = start;
        _end = end;

        var path = end - start;
        if (path != Vector2.Zero) {
            _side = new Vector2(path.Y, -path.X) / path.Length * Swing;
        }

        _count = WorldEffects.GetCount(5);
        _data = new StreamParticle[_count];
        _particles = new ParticleData[_count];
        for (var i = 0; i < _count; i++) {
            _data[i] = new StreamParticle { Lifetime = Random.Shared.Next(1500, 4500), Period = 0.25f + 0.5f * Random.Shared.NextSingle() };
            _particles[i] = new ParticleData(new Vector3(start, Z), GetColor(color));
            _particles[i].Position.W = Random.Shared.Next(3, 8) * 0.2f;
        }
    }

    public override bool Update(double time, double dt) {
        _elapsed += dt;
        for (var i = _count - 1; i >= 0; i--) {
            var data = _data[i];
            var timeLeft = data.Lifetime - _elapsed;
            if (timeLeft <= 0) {
                _count--;
                _data[i] = _data[_count];
                _particles[i] = _particles[_count];
                continue;
            }

            var position = Vector2.Lerp(_start, _end, (float)(_elapsed / data.Lifetime)) + _side * MathF.Sin((float)timeLeft / 1000f / data.Period);
            _particles[i].Position.X = position.X;
            _particles[i].Position.Y = position.Y;
        }

        Map.AddParticles(_particles, _count);
        return _count > 0;
    }
}
