using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;

namespace AlloyClient.Rendering.VertexData;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VertexObject(Vector3 position, Vector4 uv, Vector4 scale, Vector4 rotation, ExtraData extra, Color color) : IBufferData<VertexObject>, IComparable<VertexObject> {
    public Vector4 Position = new (position, 1);
    public Vector4 UV = uv;
    public Vector4 Scale = scale;
    public Vector4 Rotation = rotation; // just send angle over sin/cos values
    public Vector4 Extra = extra.Data;
    public Vector4 Color = color.ToVector4();
    public Vector4 Mask1;
    public Vector4 Mask2;
    // TODO: add 3rd mask channel and flash channel
    
    // vec4 pos
    // vec4 scale
    // vec4 rotation
    // vec4 extra
    // vec4 uv
    // ivec4 (uv tex slot, color, flash color, padding)
    // vec4 mask
    // vec4 mask fill 1
    // vec4 mask fill 2
    // vec4 mask fill 3
    // ivec4 mask/fill tex index

    public override int GetHashCode() {
        return ((((Position.GetHashCode() * 397 ^ UV.GetHashCode())
                        * 397 ^ Scale.GetHashCode())
                    * 397 ^ Rotation.GetHashCode())
                * 397 ^ Extra.GetHashCode())
            * 397 ^ Color.GetHashCode();
    }

    public override string ToString() {
        return "{{Position:" + Position + " TextureCoordinate:" + UV + "}}";
    }

    public static bool operator ==(VertexObject left, VertexObject right) {
        return left.Position == right.Position &&
               left.UV == right.UV &&
               left.Scale == right.Scale &&
               left.Rotation == right.Rotation &&
               left.Extra == right.Extra &&
               left.Color == right.Color;
    }

    public static bool operator !=(VertexObject left, VertexObject right) {
        return !(left == right);
    }

    public override bool Equals(object obj) {
        return obj != null && !(obj.GetType() != GetType()) && this == (VertexObject)obj;
    }

    public bool Equals(VertexObject other) {
        return Position.Equals(other.Position) && UV.Equals(other.UV) && Scale.Equals(other.Scale) && Rotation.Equals(other.Rotation) && Extra.Equals(other.Extra) && Color.Equals(other.Color);
    }
    
    public int CompareTo(VertexObject other) {
        if (Extra.Y < other.Extra.Y) {
            return 1;
        }

        if (Extra.Y > other.Extra.Y) {
            return -1;
        }
        
        return 0;
    }
}