using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> Two spirals that go up around a player, following it </summary>
public sealed class LevelUpEffect : ParticleEffect {

    private const uint EffectColor = 0x00FF00;
    private const double Lifetime = 2000;
    private const int Spirals = 2;
    private const float Radius = 0.5f;

    private readonly Entity _entity;
    private readonly int _points = WorldEffects.GetCount(20); // for each spiral
    private readonly ParticleData[] _particles;
    private double _elapsed;

    public LevelUpEffect(Entity entity) {
        _entity = entity;
        _particles = new ParticleData[_points * Spirals];
        Array.Fill(_particles, new ParticleData(Vector3.Zero, GetColor(EffectColor)));
    }

    public override bool Update(double time, double dt) {
        _elapsed += dt;
        if (_elapsed >= Lifetime) {
            return false;
        }

        var progress = (float)(_elapsed / Lifetime);
        var count = 0;
        for (var i = 0; i < _points; i++) {
            var offset = (float)i / _points;
            var z = progress * 2 - 1 + offset; // they come out of the ground one by one
            if (z is < 0 or > 1) {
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
}
