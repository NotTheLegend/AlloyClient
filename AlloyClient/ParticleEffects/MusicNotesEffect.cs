using System.Collections.Generic;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> Music notes that go out from a player in every direction, for lutes </summary>
public sealed class MusicNotesEffect : ParticleEffect {

    private const string Sprites = "lofiParticlesMusicNotes";
    private const int SpriteCount = 9;
    private const uint GlowColor = 0xFFCF40;
    private const double Lifetime = 20 * SparkInterval;

    private readonly Entity _entity;
    private readonly float _radius;
    private readonly float _size;
    private readonly EntityTexture[] _notes;
    private double _elapsed;

    public MusicNotesEffect(Entity entity, float radius) {
        _entity = entity;
        _radius = radius;
        _size = entity.CurrentTexture.RawH() - SpriteAtlasData.Padding * 2 > 8 ? 1.6f : 1f; // bigger for 16x16 skins
        _notes = new EntityTexture[WorldEffects.GetCount(8 + (int)(radius * 2))];
        for (var i = 0; i < _notes.Length; i++) {
            _notes[i] = EntityTexture.CreateProjectile(Main.Atlas.GetAtlasData(Sprites, Random.Shared.Next(SpriteCount)));
        }
    }

    public override bool Update(double time, double dt) {
        _elapsed += dt;
        return _elapsed < Lifetime;
    }

    public override void Draw(List<EntityVertexData> targets, in DepthMatrix matrix) {
        var progress = (float)(_elapsed / Lifetime);
        var distance = _radius * (1 - MathF.Pow(2, -10 * progress)); // most of the way at the start
        for (var i = 0; i < _notes.Length; i++) {
            var angle = i * MathHelper.TwoPi / _notes.Length;
            var position = _entity.Position + new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * distance;
            var rotation = -angle - Settings.CameraAngle;

            var info = new EntityVertexInfo(EntityVertexType.Projectile, true) {
                SortId = 0.5f + 0.4f * (position.X * matrix.M12 + position.Y * matrix.M22 + matrix.M42) + i * 0.0001f
            };
            targets.Add(new EntityVertexData(new Vector3(position, 0), _notes[i].UV, _notes[i].Scale,
                new Vector4(MathF.Sin(-rotation), MathF.Cos(-rotation), _size, -1f), info, Color.RGB(GlowColor)));
        }
    }
}
