using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> Particles that float up, either around an entity or where they started </summary>
public class RisingEffect : ParticleEffect {

    private const uint TeleportColor = 0x0000FF;

    private struct RisingParticle {
        public Vector2 Offset;
        public float Speed; // tiles per ms
        public double TimeLeft;
    }

    private readonly Entity _target; // null if it stays in place
    private readonly RisingParticle[] _data;
    private readonly ParticleData[] _particles;
    private int _count;

    private RisingEffect(Entity target, Vector2 position, int count) {
        _target = target;
        _position = position;
        _data = new RisingParticle[count];
        _particles = new ParticleData[count];
    }

    public static RisingEffect Heal(Entity target, uint color, int amount = 10) {
        var count = WorldEffects.GetCount(amount);
        var effect = new RisingEffect(target, target.Position, count);
        var start = Random.Shared.NextSingle() * MathHelper.TwoPi;
        for (var i = 0; i < count; i++) {
            effect.Add(start + i * MathHelper.TwoPi / count, 0.3f + 0.4f * Random.Shared.NextSingle(), 0.3f * Random.Shared.NextSingle(), Random.Shared.Next(3, 8) * 0.2f, 0.1f + 0.1f * Random.Shared.NextSingle(), 1000, color);
        }
        return effect;
    }

    public static RisingEffect Teleport(Vector2 position) {
        var count = WorldEffects.GetCount(20);
        var effect = new RisingEffect(null, position, count);
        for (var i = 0; i < count; i++) {
            effect.Add(MathHelper.TwoPi * Random.Shared.NextSingle(), 0.7f * Random.Shared.NextSingle(), 0f, 0.5f, 0.1f, Random.Shared.Next(500, 1500), TeleportColor);
        }
        return effect;
    }

    private void Add(float angle, float distance, float z, float size, float speed, double lifetime, uint color) {
        var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
        _data[_count] = new RisingParticle { Offset = offset, Speed = speed * 0.008f, TimeLeft = lifetime };

        var particle = new ParticleData(new Vector3(_position + offset, z), GetColor(color));
        particle.Position.W = size;
        _particles[_count] = particle;
        _count++;
    }

    public override bool Update(double time, double dt) {
        if (_target != null) {
            _position = _target.Position;
        }

        for (var i = _count - 1; i >= 0; i--) {
            ref var data = ref _data[i];
            data.TimeLeft -= dt;
            if (data.TimeLeft <= 0) {
                _count--;
                _data[i] = _data[_count];
                _particles[i] = _particles[_count];
                continue;
            }

            ref var particle = ref _particles[i];
            particle.Position.X = _position.X + data.Offset.X;
            particle.Position.Y = _position.Y + data.Offset.Y;
            particle.Position.Z += data.Speed * (float)dt;
        }

        Map.AddParticles(_particles, _count);
        return _count > 0;
    }
}
