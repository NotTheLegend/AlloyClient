using System.Xml.Linq;

namespace AlloyClient.Assets.XmlStructs;

/// <summary> Particles that an object always has around it </summary>
public class EffectProperties {
    public readonly string Id;
    public readonly uint Color;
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

    public EffectProperties(XElement e) {
        Id = e.Value.Trim();
        Color = e.GetAttribute<uint>("color");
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
    }

    // 0 is the same as not having it, like in AS3
    private static float GetNumber(XElement e, string name, float fallback = 0) {
        var value = e.GetAttribute<float>(name);
        return value == 0 ? fallback : value;
    }
}
