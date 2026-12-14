using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;

namespace AlloyClient.Rendering.VertexData;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VertexObject(Vector3 position, Vector4 uv, int uvLayer, Vector4 scale, Vector4 rotation, ExtraData extra, Color color) : IBufferData<VertexObject>, IComparable<VertexObject> {
    public Vector4 Position = new (position, 1);
    public Vector4 Scale = scale;
    public Vector4 Rotation = rotation; // just send angle over sin/cos values
    public Vector4 Extra = extra.Data;
    public Vector4 UV = uv;
    
    public int UVLayer = uvLayer;
    public uint Color = color.PackedValue;
    public uint FlashColor;
    private uint _padding;
    
    public Vector4 Mask;
    public Vector4 MaskFill1;
    public Vector4 MaskFill2;
    public Vector4 MaskFill3;
    
    public int MaskLayer;
    public int MaskFill1Layer;
    public int MaskFill2Layer;
    public int MaskFill3Layer;

    public override int GetHashCode() {
        var hash = new HashCode();
        hash.Add(Position);
        hash.Add(Scale);
        hash.Add(Rotation);
        hash.Add(Extra);
        hash.Add(UV);
        hash.Add(UVLayer);
        hash.Add(Color);
        hash.Add(FlashColor);
        hash.Add(Mask);
        hash.Add(MaskFill1);
        hash.Add(MaskFill2);
        hash.Add(MaskFill3);
        hash.Add(HashCode.Combine(MaskLayer, MaskFill1Layer, MaskFill2Layer, MaskFill3Layer));
        return hash.ToHashCode();
    }

    public override string ToString() {
        return "{{Position:" + Position + " TextureCoordinate:" + UV + " Layer:" + UVLayer + "}}";
    }

    public static bool operator ==(VertexObject left, VertexObject right) => left.Equals(right);

    public static bool operator !=(VertexObject left, VertexObject right) => !left.Equals(right);

    public override bool Equals(object obj) => obj is VertexObject other && Equals(other);

    public bool Equals(VertexObject other) {
        return Position.Equals(other.Position) && 
               Scale.Equals(other.Scale) && 
               Rotation.Equals(other.Rotation) && 
               Extra.Equals(other.Extra) &&
               UV.Equals(other.UV) && 
               UVLayer == other.UVLayer && 
               Color == other.Color && 
               FlashColor == other.FlashColor &&
               Mask.Equals(other.Mask) && 
               MaskFill1.Equals(other.MaskFill1) && 
               MaskFill2.Equals(other.MaskFill2) && 
               MaskFill3.Equals(other.MaskFill3) &&
               MaskLayer == other.MaskLayer && 
               MaskFill1Layer == other.MaskFill1Layer && 
               MaskFill2Layer == other.MaskFill2Layer && 
               MaskFill3Layer == other.MaskFill3Layer;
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
