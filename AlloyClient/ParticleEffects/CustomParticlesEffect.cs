using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Everything about these particles comes from the XML </summary>
public class CustomParticlesEffect : ParticleEffect {

    private const float PixelsPerSize = 5; // the XML has them in pixels

    private struct CustomParticle {
        public Vector3 Velocity; // tiles per second
        public float TimeLeft;
    }

    private readonly Entity _target;
    private readonly EffectProperties _props;
    private readonly Vector4 _color;
    private readonly CustomParticle[] _data;
    private readonly ParticleData[] _particles;
    private int _count;
    private float _pending;

    public CustomParticlesEffect(EffectProperties props, Entity target) {
        _props = props;
        _target = target;
        _color = GetColor(props.Color);

        var capacity = (int)MathF.Ceiling(props.Rate * (props.Life + props.LifeVariance)) + 1;
        _data = new CustomParticle[capacity];
        _particles = new ParticleData[capacity];
    }

    public override bool Update(double time, double dt) {
        var delta = (float)(dt / 1000);
        for (var i = _count - 1; i >= 0; i--) {
            ref var data = ref _data[i];
            data.TimeLeft -= delta;
            if (data.TimeLeft <= 0) {
                _count--;
                _data[i] = _data[_count];
                _particles[i] = _particles[_count];
                continue;
            }

            data.Velocity.Z += _props.RiseAcceleration * delta;
            ref var particle = ref _particles[i];
            particle.Position.X += data.Velocity.X * delta;
            particle.Position.Y += data.Velocity.Y * delta;
            particle.Position.Z += data.Velocity.Z * delta;
        }

        _pending += (Settings.ReducedParticles ? _props.Rate / 2 : _props.Rate) * delta;
        for (; _pending >= 1; _pending--) {
            if (_count < _data.Length) {
                Add();
            }
        }

        Map.AddParticles(_particles, _count);
        return true;
    }

    private void Add() {
        var random = Random.Shared;
        _data[_count] = new CustomParticle {
            Velocity = new Vector3(
                _props.Speed + random.PlusMinus(_props.SpeedVariance),
                _props.Speed + random.PlusMinus(_props.SpeedVariance),
                _props.Rise + random.PlusMinus(_props.RiseVariance)),
            TimeLeft = _props.Life + random.PlusMinus(_props.LifeVariance)
        };

        var position = new Vector3(
            _target.X + random.PlusMinus(_props.RangeX),
            _target.Y + random.PlusMinus(_props.RangeY),
            _target.Z + _props.OffsetZ);
        _particles[_count] = new ParticleData(position, _color);
        _particles[_count].Position.W = _props.Size / PixelsPerSize;
        _count++;
    }
}
