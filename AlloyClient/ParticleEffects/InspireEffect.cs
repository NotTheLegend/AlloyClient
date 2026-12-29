using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> Two spirals around a player that quickly go up </summary>
public sealed class InspireEffect : ParticleEffect {

    private const uint EffectColor = 0xFFBA00;
    private const double Lifetime = 1000;
    private const int Spirals = 2;
    private const float Radius = 0.5f;

    private readonly Entity _entity;
    private readonly int _points = WorldEffects.GetCount(5); // for each spiral
    private readonly ParticleData[] _particles;
    private readonly bool[] _isDone; // the ones that got to the top
    private double _elapsed;

    public InspireEffect(Entity entity) {
        _entity = entity;
        _particles = new ParticleData[_points * Spirals];
        _isDone = new bool[_points];
        Array.Fill(_particles, new ParticleData(Vector3.Zero, GetColor(EffectColor)));
    }

    public override bool Update(double time, double dt) {
        _elapsed += dt;
        if (_elapsed >= Lifetime) {
            return false;
        }

        var progress = EaseOutBack((float)(_elapsed / Lifetime));
        var count = 0;
        for (var i = 0; i < _points; i++) {
            var offset = (float)i / _points;
            var z = progress * 2 - 1 + offset; // they come out of the ground one by one
            _isDone[i] |= z > 1;
            if (z < 0 || _isDone[i]) {
                continue;
            }

            for (var spiral = 0; spiral < Spirals; spiral++) {
                var angle = MathHelper.TwoPi * (offset + progress + (float)spiral / Spirals);
                var position = _entity.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Radius;
                _particles[count++].Position.Xyz = new Vector3(position, z);
            }
        }

        Map.AddParticles(_particles, count);
        return true;
    }

    // Goes a bit past the end and comes back
    private static float EaseOutBack(float progress) {
        const float overshoot = 1.70158f;
        var left = progress - 1;
        return left * left * ((overshoot + 1) * left + overshoot) + 1;
    }
}
