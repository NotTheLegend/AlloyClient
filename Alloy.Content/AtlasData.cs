using System.Runtime.InteropServices;
using OpenTK.Mathematics;

namespace Alloy.Content;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct AtlasData : IEquatable<AtlasData> {
    
    public float U;
    public float V;
    public float W;
    public float H;
    public int Layer;

    private AtlasData(float u, float v, float w, float h, int layer) {
        U = u;
        V = v;
        W = w;
        H = h;
        Layer = layer;
    }

    public static AtlasData FromRaw(int u, int v, int w, int h, int layer) {
        return new AtlasData {
            U = u / SpriteAtlasData.AtlasSize,
            V = v / SpriteAtlasData.AtlasSize,
            W = w / SpriteAtlasData.AtlasSize,
            H = h / SpriteAtlasData.AtlasSize,
            Layer = layer
        };
    }

    public void RemovePadding(uint pixels = 1) {
        U += SpriteAtlasData.Padding * pixels / SpriteAtlasData.AtlasSize;
        V += SpriteAtlasData.Padding * pixels / SpriteAtlasData.AtlasSize;
        W -= SpriteAtlasData.Padding * pixels * 2 / SpriteAtlasData.AtlasSize;
        H -= SpriteAtlasData.Padding * pixels * 2 / SpriteAtlasData.AtlasSize;
    }

    public Vector4 ToVector4(bool removePad = false) {
        if (removePad) {
            RemovePadding();
        }
        
        return new Vector4(U, V, W, H);
    }

    public AtlasData Rotate(int steps) {
        steps = (steps % 4 + 4) % 4;
        return steps switch {
            0 => new AtlasData(U, V, W, H, Layer),
            1 => new AtlasData(V + H, U, -H, W, Layer),
            2 => new AtlasData(U + W, V + H, -W, -H, Layer),
            3 => new AtlasData(V, U + W, H, -W, Layer),
            _ => new AtlasData(U, V, W, H, Layer)
        };
    }
    
    public int RawU() => (int)(U * SpriteAtlasData.AtlasSize);

    public int RawV() => (int)(V * SpriteAtlasData.AtlasSize);

    public int RawW() => (int)(W * SpriteAtlasData.AtlasSize);

    public int RawH() => (int)(H * SpriteAtlasData.AtlasSize);

    public static bool operator ==(AtlasData left, AtlasData right) => left.Equals(right);

    public static bool operator !=(AtlasData left, AtlasData right) => !(left == right);

    public bool Equals(AtlasData other) => U.Equals(other.U) && V.Equals(other.V) && W.Equals(other.W) && H.Equals(other.H) && Layer == other.Layer;

    public override bool Equals(object obj) => obj is AtlasData other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(U, V, W, H, Layer);

    public override string ToString() => $"U: {U}, V: {V}, W: {W}, H: {H}, Layer: {Layer}";
}

public struct AnimationAtlasData {
    public AtlasData[] FaceRight;
    public AtlasData[] FaceDown;
    public AtlasData[] FaceUp;
}