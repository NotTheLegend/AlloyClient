using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> Particles that get pulled into an entity, faster and faster </summary>
public class FlowEffect : ParticleEffect {

    private const float Acceleration = 8f; // tiles per second
    private const float EndDistance = 0.5f;

    private readonly Entity _target;
    private readonly float[] _speeds;
    private readonly ParticleData[] _particles;
    private int _count;

    public FlowEffect(Vector2 start, Entity target, uint color) {
        _target = target;
        _count = WorldEffects.GetCount(5);
        _speeds = new float[_count];
        _particles = new ParticleData[_count];
        for (var i = 0; i < _count; i++) {
            _speeds[i] = Random.Shared.NextSingle() * 5f;
            _particles[i] = new ParticleData(new Vector3(start, 0.5f), GetColor(color));
            _particles[i].Position.W = Random.Shared.Next(3, 8) * 0.2f;
        }
    }

    public override bool Update(double time, double dt) {
        var seconds = (float)(dt / 1000);
        for (var i = _count - 1; i >= 0; i--) {
            _speeds[i] += Acceleration * seconds;

            ref var particle = ref _particles[i];
            var toTarget = _target.Position - particle.Position.Xy;
            var distance = toTarget.Length;
            var step = _speeds[i] * seconds;
            if (distance - step < EndDistance) {
                _count--;
                _speeds[i] = _speeds[_count];
                _particles[i] = _particles[_count];
                continue;
            }

            particle.Position.Xy += toTarget / distance * step;
        }

        Map.AddParticles(_particles, _count);
        return _count > 0;
    }
}
