using System.Collections.Generic;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Rendering.VertexData;

namespace AlloyClient.ParticleEffects;

public abstract class ParticleEffect {

    protected const double SparkInterval = 1000d / 60; // so high frame rates don't create more particles

    protected Vector2 _position;

    public void SetEntityPosition(Vector2 pos) => _position = pos;

    public abstract bool Update(double time, double dt);

    /// <summary> Only for the ones that use sprites, particles are added when updating </summary>
    public virtual void Draw(List<EntityVertexData> targets, in DepthMatrix matrix) { }

    protected Vector4 GetColor(uint rgb) {
        var r = (byte)(rgb >> 16);
        var g = (byte)(rgb >> 8);
        var b = (byte)rgb;
        return new Vector4(r / 255f, g / 255f, b / 255f, -1);
    }

    /// <summary> Somewhere between both colors </summary>
    protected static uint GetRandomColor(uint from, uint to) {
        var progress = Random.Shared.NextSingle();
        return Mix(from, to, progress, 16) | Mix(from, to, progress, 8) | Mix(from, to, progress, 0);
    }

    /// <summary> Almost the same color, a bit brighter or darker </summary>
    protected static uint GetRandomColor(uint color) => GetRandomColor(color, Mix(color, 0, 0.2f, 16) | Mix(color, 0, 0.2f, 8) | Mix(color, 0, 0.2f, 0));

    private static uint Mix(uint from, uint to, float progress, int shift) {
        var (start, end) = (from >> shift & 0xFF, to >> shift & 0xFF);
        return (uint)(start + ((float)end - start) * progress) << shift;
    }

    public static ParticleEffect FromProperties(EffectProperties props, Entity entity) {
        return props?.Id switch {
            "Healing" => new HealingEffect(entity),
            "Fountain" => new FountainEffect(props.Color, entity),
            "FountainSnowy" => new SnowyFountainEffect(props, entity),
            "Gas" => new GasEffect(props, entity),
            "Vent" => BubblesEffect.Vent(entity),
            "Bubbles" => BubblesEffect.Bubbles(props, entity),
            "Vortex" => new VortexEffect(props, entity),
            "SkyBeam" => new SkyBeamEffect(props, entity),
            "Snowflake" => new SnowflakeEffect(props, entity),
            "Circle" => ShapeEffect.Circle(props, entity),
            "Heart" => ShapeEffect.Heart(props, entity),
            "ExplosionComplex" => new BlastEffect(props, entity),
            "XMLEffect" => SpriteParticlesEffect.Create(props, entity),
            "CustomParticles" => new CustomParticlesEffect(props, entity),
            _ => null
        };
    }

}