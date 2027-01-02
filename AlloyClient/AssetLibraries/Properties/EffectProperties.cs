using System.Xml.Linq;

namespace AlloyClient.AssetLibraries.Properties;

/// <summary> Particles that an object always has around it </summary>
public class EffectProperties {
    public readonly string Id;
    public readonly uint Color;
    public readonly uint Color2; // same as the other one if it doesn't have it
    public readonly string Particle; // only for the ones with sprites
    public readonly float Cooldown; // same, in seconds
    public readonly float Rate; // per second
    public readonly float Life; // in seconds
    public readonly float LifeVariance;
    public readonly float Speed;
    public readonly float SpeedVariance;
    public readonly float Size;
    public readonly float Rise;
    public readonly float RiseVariance;
    public readonly float RiseAcceleration;
    public readonly int RangeX;
    public readonly int RangeY;
    public readonly float OffsetZ;
    public readonly float Spread;
    public readonly float MinRadius;
    public readonly float MaxRadius;
    public readonly int Amount;

    public EffectProperties(XElement e) {
        Id = e.Value.Trim();
        Color = e.GetAttribute<uint>("color");
        Color2 = e.HasAttribute("color2") ? e.GetAttribute<uint>("color2") : Color;
        Particle = e.GetAttribute<string>("particle");
        Cooldown = GetNumber(e, "cooldown");
        Rate = GetNumber(e, "rate", 5);
        Life = GetNumber(e, "life", 1);
        LifeVariance = GetNumber(e, "lifeVariance");
        Speed = GetNumber(e, "speed");
        SpeedVariance = GetNumber(e, "speedVariance", 0.5f);
        Size = GetNumber(e, "size", 3);
        Rise = GetNumber(e, "rise", 3);
        RiseVariance = GetNumber(e, "riseVariance");
        RiseAcceleration = GetNumber(e, "riseAcc");
        RangeX = (int)GetNumber(e, "rangeX");
        RangeY = (int)GetNumber(e, "rangeY");
        OffsetZ = GetNumber(e, "zOffset");
        Spread = GetNumber(e, "spread");
        MinRadius = GetNumber(e, "minRadius");
        MaxRadius = GetNumber(e, "maxRadius", 1);
        Amount = (int)GetNumber(e, "amount", 1);
    }

    // 0 is the same as not having it, like in AS3
    private static float GetNumber(XElement e, string name, float fallback = 0) {
        var value = e.GetAttribute<float>(name);
        return value == 0 ? fallback : value;
    }
}
