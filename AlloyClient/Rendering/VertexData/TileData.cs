using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;

namespace AlloyClient.Rendering.VertexData;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct TileData(Vector4 posOffset, Vector4 uv, Vector4 animate, Vector4 mask) : IBufferData<TileData> {

    public Vector4 Position = posOffset;
    public Vector4 UV = uv;
    public Vector4 Animate = animate;
    public Vector4 Mask = mask;
    public float Swizzle;
    public int UVLayer;
    public int MaskLayer;
    public int Walls; // which of the tiles around it have one, see MapTile

    public override int GetHashCode() => HashCode.Combine(Position, UV, Animate, Mask, Swizzle, UVLayer, MaskLayer, Walls);

    public override string ToString() {
        return "{{TextureCoordinate:" + UV + "}}";
    }

    public static bool operator ==(TileData left, TileData right) {
        return left.UV == right.UV &&
               left.Position == right.Position &&
               left.Animate == right.Animate &&
               left.Mask == right.Mask &&
               left.Swizzle == right.Swizzle &&
               left.UVLayer == right.UVLayer &&
               left.MaskLayer == right.MaskLayer &&
               left.Walls == right.Walls;
    }

    public static bool operator !=(TileData left, TileData right) {
        return !(left == right);
    }

    public override bool Equals(object obj) {
        return obj != null && !(obj.GetType() != GetType()) && this == (TileData)obj;
    }

    public bool Equals(TileData other) {
        return this == other;
    }
}