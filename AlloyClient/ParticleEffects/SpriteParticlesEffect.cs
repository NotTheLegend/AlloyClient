using System.Collections.Generic;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

/// <summary> Small animated sprites that go out in a random direction, like mist or steam. XMLEffect over there </summary>
public sealed class SpriteParticlesEffect : ParticleEffect {

    private const float FrameTime = 0.2f; // in seconds
    private const float Speed = 0.5f;
    private const float MinCooldown = 0.05f;

    // From the Flash client's particle XML
    private static readonly (string Name, SpriteParticle Particle)[] Particles = [
        ("SwirlingMist", new SpriteParticle("lofiParts", [1, 2, 3, 4, 5, 6, 0, 7, 8, 9, 10, 11, 12, 13], 0f)),
        ("Steam", new SpriteParticle("HanamiParts", [0, 1, 2, 3, 4, 5, 6, 7], 0.2f)),
        ("Dirt", new SpriteParticle("HanamiParts", [0, 1, 2, 3, 4, 5, 6, 7], -0.5f))
    ];

    private readonly record struct SpriteParticle(string File, int[] Frames, float Z) {
        public float Duration => Frames.Length * FrameTime;
    }

    private struct MovingSprite {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Elapsed;
    }

    private readonly Entity _target;
    private readonly SpriteParticle _particle;
    private readonly EntityTexture[] _frames;
    private readonly float _cooldown;
    private readonly List<MovingSprite> _sprites = [];
    private float _cooldownLeft;

    private SpriteParticlesEffect(EffectProperties props, Entity target, SpriteParticle particle) {
        _target = target;
        _particle = particle;
        _cooldown = Math.Max(props.Cooldown, MinCooldown);
        _frames = Array.ConvertAll(particle.Frames, index => EntityTexture.Create(Main.Atlas.GetAtlasData(particle.File, index), false));
    }

    public static SpriteParticlesEffect Create(EffectProperties props, Entity target) {
        foreach (var (name, particle) in Particles) {
            if (name == props.Particle) {
                return new SpriteParticlesEffect(props, target, particle);
            }
        }

        return null;
    }

    public override bool Update(double time, double dt) {
        var delta = (float)(dt / 1000);
        for (var i = _sprites.Count - 1; i >= 0; i--) {
            var sprite = _sprites[i];
            sprite.Elapsed += delta;
            sprite.Position += sprite.Velocity * delta;
            if (sprite.Elapsed < _particle.Duration) {
                _sprites[i] = sprite;
            } else {
                _sprites[i] = _sprites[^1];
                _sprites.RemoveAt(_sprites.Count - 1);
            }
        }

        _cooldownLeft -= delta;
        if (_cooldownLeft < 0) {
            _cooldownLeft = Settings.ReducedParticles ? _cooldown * 2 : _cooldown;
            var angle = Random.Shared.NextSingle() * MathHelper.TwoPi;
            _sprites.Add(new MovingSprite { Position = _target.Position, Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Speed });
        }

        return true;
    }

    public override void Draw(List<EntityVertexData> targets, in DepthMatrix matrix) {
        for (var i = 0; i < _sprites.Count; i++) {
            var sprite = _sprites[i];
            var frame = _frames[Math.Min((int)(sprite.Elapsed / FrameTime), _frames.Length - 1)];
            var info = new EntityVertexInfo(EntityVertexType.GameObject, true) {
                SortId = 0.5f + 0.4f * (sprite.Position.X * matrix.M12 + sprite.Position.Y * matrix.M22 + matrix.M42) + i * 0.00001f
            };
            targets.Add(new EntityVertexData(new Vector3(sprite.Position, _particle.Z), frame.UV, frame.Scale, new Vector4(0f, 1f, 1f, -1f), info, Color.Black));
        }
    }
}
