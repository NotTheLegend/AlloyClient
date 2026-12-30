using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;

namespace AlloyClient.Rendering.VertexData;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct EntityVertexData : IBufferData<EntityVertexData>, IComparable<EntityVertexData> {

    public Vector3 Position => _position.Xyz;
    public AtlasData Texture => new() { U = UV.X, V = UV.Y, W = UV.Z, H = UV.W, Index = TextureInfo.X };

    public float SortId => Info.Z;

    private Vector4 _position; // xyz, w = 1 if the shader has to find out the depth
    private Vector4 Scale;
    private Vector4 Rotation;
    private Vector4 Info; // (type, shade, sort, alpha)
    private Vector4 UV; // uv
    private Vector4i TextureInfo; // (uv texture index, color, flash, sink)
    private Vector4 Mask; // uv
    private Vector4 MaskFill1; // uv
    private Vector4 MaskFill2; // uv
    private Vector4 MaskFill3; // uv
    private Vector4i MaskLayers; // mask uv texture indexs

    public EntityVertexData(Vector3 position, AtlasData atlasData, Vector4 scale, Vector4 rotation, EntityVertexInfo info, Color color = new()) {
        _position = new Vector4(position, 0);
        Scale = scale;
        Rotation = rotation;
        Info = (Vector4)info;
        UV = atlasData.ToVector4();
        TextureInfo.X = atlasData.Index;
        TextureInfo.Y = (int)color.PackedValue;
    }

    public float GetHeightOffset(float idk, float size) => idk * Scale.Y * size + Scale.W * size;

    public void SetPosition(Vector3 position) => _position.Xyz = position;
    
    /// <summary> Only for walls. Their depth comes from the middle of their tile, so it's still right after the camera moves </summary>
    /// <param name="offset"> On top of that </param>
    public void SetGroundDepth(float offset) {
        _position.W = 1;
        Info.Z = offset;
    }

    public void SetSink(float sinkTexels) => TextureInfo.W = BitConverter.SingleToInt32Bits(sinkTexels);

    public void SetScale(Vector4 data) => Scale = data;
    
    public void SetRotation(Vector4 data) => Rotation = data;

    public void SetInfo(EntityVertexInfo data) => Info = (Vector4)data;
    
    public void SetTexture(AtlasData data) {
        UV = data.ToVector4();
        TextureInfo.X = data.Index;
    }

    public void SetColor(Color color) => TextureInfo.Y = (int)color.PackedValue;

    public void SetFlash(uint flash) => TextureInfo.Z = (int)flash;

    public void SetMask(AtlasData mask) {
        Mask = mask.ToVector4();
        MaskLayers.X = mask.Index;
    }
    
    public void SetDyes(AtlasData tex1, AtlasData tex2, AtlasData tex3) {
        MaskFill1 = tex1.ToVector4();
        MaskFill2 = tex2.ToVector4();
        MaskFill3 = tex3.ToVector4();
        MaskLayers.Yzw = new Vector3i(tex1.Index, tex2.Index, tex3.Index);
    }
    
    public override int GetHashCode() {
        var hash = new HashCode();
        hash.Add(_position);
        hash.Add(Scale);
        hash.Add(Rotation);
        hash.Add(Info);
        hash.Add(UV);
        hash.Add(TextureInfo);
        hash.Add(Mask);
        hash.Add(MaskFill1);
        hash.Add(MaskFill2);
        hash.Add(MaskFill3);
        hash.Add(MaskLayers);
        return hash.ToHashCode();
    }
    
    public static bool operator ==(EntityVertexData left, EntityVertexData right) => left.Equals(right);

    public static bool operator !=(EntityVertexData left, EntityVertexData right) => !left.Equals(right);

    public override bool Equals(object obj) => obj is EntityVertexData other && Equals(other);

    public bool Equals(EntityVertexData other) {
        return _position.Equals(other._position) && 
               Scale.Equals(other.Scale) && 
               Rotation.Equals(other.Rotation) && 
               Info.Equals(other.Info) &&
               UV.Equals(other.UV) && 
               TextureInfo == other.TextureInfo && 
               Mask.Equals(other.Mask) && 
               MaskFill1.Equals(other.MaskFill1) && 
               MaskFill2.Equals(other.MaskFill2) && 
               MaskFill3.Equals(other.MaskFill3) &&
               MaskLayers == other.MaskLayers;
    }

    public int CompareTo(EntityVertexData other) {
        if (Info.Z < other.Info.Z) {
            return 1;
        }

        if (Info.Z > other.Info.Z) {
            return -1;
        }

        return 0;
    }
}