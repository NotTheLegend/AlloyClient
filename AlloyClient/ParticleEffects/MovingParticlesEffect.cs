using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> For effects where every particle just moves on its own until its time is over </summary>
public abstract class MovingParticlesEffect(Entity target, int capacity = 32) : ParticleEffect {

    private const double MaxCatchUp = 400; // after a long frame, or for the first one

    protected struct MovingParticle {
        public Vector3 Velocity; // tiles per second
        public float TimeLeft; // in seconds
        public float Lifetime;
        public float Size; // 1 is the size of a sprite's pixel
    }

    protected readonly Entity Target = target;

    private MovingParticle[] _data = new MovingParticle[capacity];
    private ParticleData[] _particles = new ParticleData[capacity];
    private int _count;
    private double _sinceSpawn = MaxCatchUp;

    protected bool IsEmpty => _count == 0;

    protected void Add(Vector3 position, uint color, MovingParticle data) {
        if (_count == _data.Length) {
            Array.Resize(ref _data, _count * 2);
            Array.Resize(ref _particles, _count * 2);
        }

        data.TimeLeft = data.Lifetime;
        _data[_count] = data;
        _particles[_count] = new ParticleData(position, GetColor(color));
        _particles[_count].Position.W = data.Size;
        _count++;
    }

    /// <summary> How many particles have to be added on this frame </summary>
    /// <param name="interval"> Time between each one, in milliseconds </param>
    protected int GetSpawnCount(double dt, double interval) {
        if (Settings.ReducedParticles) {
            interval *= 2;
        }

        _sinceSpawn = Math.Min(_sinceSpawn + dt, MaxCatchUp);
        var count = (int)(_sinceSpawn / interval);
        _sinceSpawn -= count * interval;
        return count;
    }

    /// <summary> For anything else than going straight, called before moving it </summary>
    /// <returns> False to remove it before its time is over </returns>
    protected virtual bool Steer(ref MovingParticle data, ref ParticleData particle, float delta) => true;

    protected void MoveParticles(double dt) {
        var delta = (float)(dt / 1000);
        for (var i = _count - 1; i >= 0; i--) {
            ref var data = ref _data[i];
            ref var particle = ref _particles[i];
            data.TimeLeft -= delta;
            if (data.TimeLeft <= 0 || !Steer(ref data, ref particle, delta)) {
                _count--;
                _data[i] = _data[_count];
                _particles[i] = _particles[_count];
                continue;
            }

            particle.Position.X += data.Velocity.X * delta;
            particle.Position.Y += data.Velocity.Y * delta;
            particle.Position.Z += data.Velocity.Z * delta;
        }

        Map.AddParticles(_particles, _count);
    }
}
