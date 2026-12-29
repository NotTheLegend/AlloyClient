using System.Collections.Generic;
using AlloyClient.Assets.XmlStructs;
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

    public static ParticleEffect FromProperties(EffectProperties props, Entity entity) {
        return props?.Id switch {
            "Fountain" => new FountainEffect(),
            "CustomParticles" => new CustomParticlesEffect(props, entity),
            _ => null
        };
    }

}