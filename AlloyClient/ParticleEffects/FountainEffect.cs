using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

public class FountainEffect : ParticleEffect {

    private const int Buffer = 50;
    private const float Size = 1.5f;
    private const uint DefaultColor = 0x4165D5;

    private int _count;
    private readonly ParticleData[] _particles = new ParticleData[Buffer]; // ssbo data
    private readonly FountainParticle[] _data = new FountainParticle[Buffer]; // varying per particle data

    private readonly Entity _target;
    private readonly Vector4 _color;

    private double _lastUpdate = -1;

    public FountainEffect(uint color, Entity target) {
        _target = target;
        _color = GetColor(color == 0 ? DefaultColor : color);
    }
    
    public override bool Update(double time, double dt) {
        _lastUpdate = Math.Max(_lastUpdate, Math.Max(0, time - 400)); // also when it wasn't updated for a while, nothing is while it's far away
        
        var count = (int)(time / 50);
        var start = (int)(_lastUpdate / 50);

        for (var i = start; i < count; i++) {
            if (_count == Buffer) break;
            
            _data[_count] = new FountainParticle(time, MathHelper.TwoPi * Random.Shared.NextSingle());
            _particles[_count] = new ParticleData(SetStartPosition(_data[_count], time), _color);
            _particles[_count].Position.W = Size;
            
            _count++;
        }

        for (var i = _count - 1; i >= 0; i--) {
            var data = _data[i];
            
            var t = (float) (time - data.StartTime) / 1000f;
            var z = 0.75f + FountainParticle.VI * t + FountainParticle.G * (t * t);

            if (z <= 0) {
                _particles[i] = _particles[_count - 1];
                _data[i] = _data[_count - 1];
                _count--;
                continue;
            }
            
            ref var part = ref _particles[i];
            part.Position.X += data.Velocity.X * (float) (dt * 0.0008);
            part.Position.Y += data.Velocity.Y * (float) (dt * 0.0008);
            part.Position.Z = z;
        }
        
        Map.AddParticles(_particles, _count); // span.copyto ssbo data to per frame array

        _lastUpdate = time;
        return true;
    }

    private Vector3 SetStartPosition(FountainParticle data, double time) {
        var dt = (float)(time - data.StartTime) * 0.0008f;
        var t = dt / 1000;
        var pos = new Vector3(_target.Position, 0.75f + FountainParticle.VI * t + FountainParticle.G * (t * t));
        pos.X += data.Velocity.X * dt;
        pos.Y += data.Velocity.Y * dt;
        return pos;
    }
}