using System;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Extra;

public struct ColorTransform : IEquatable<ColorTransform> {

    public static readonly ColorTransform Default = new ColorTransform(1f, 1f, 1f, 1f);
    
    private Vector4 _mult = new Vector4(1f);
    private Vector4i _add = Vector4i.Zero;

    public ColorTransform(float redMult, float greenMult, float blueMult, float alphaMult) : this(redMult, greenMult, blueMult, alphaMult, 0, 0, 0, 0) { }

    public ColorTransform(byte redOff, byte greenOff, byte blueOff, byte alphaOff) : this(1, 1, 1, 1, redOff, greenOff, blueOff, alphaOff) { }

    public ColorTransform(float redMult, float greenMult, float blueMult, float alphaMult, byte redOff, byte greenOff, byte blueOff, byte alphaOff) {
        _mult = new Vector4(redMult, greenMult, blueMult, alphaMult);
        _add = new Vector4i(redOff, greenOff, blueOff, alphaOff);
    }
    
    public static ColorTransform operator *(ColorTransform value1, ColorTransform value2) {
        value1._mult *= value2._mult;
        value1._add += value2._add;
        return value1;
    }

    internal Vector4 Mult => _mult;

    internal Vector4i Add => _add;

    public bool Equals(ColorTransform other) {
        return _mult.Equals(other._mult) && _add.Equals(other._add);
    }

    public override bool Equals(object obj) {
        return obj is ColorTransform other && Equals(other);
    }

    public override int GetHashCode() {
        return HashCode.Combine(_mult, _add);
    }

    public static bool operator ==(ColorTransform left, ColorTransform right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(ColorTransform left, ColorTransform right)
    {
        return !(left == right);
    }
}