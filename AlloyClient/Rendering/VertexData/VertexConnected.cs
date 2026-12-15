using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Rendering.VertexData;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VertexConnected(Vector3 position, Vector2 baseUV, AtlasData texture, float shade, bool repeat) : IVertexData<VertexConnected> {
    public Vector3 Position = position;
    public Vector2 BaseUV = baseUV; // goes past 0 to 1 where the texture repeats
    public Vector4 UV = texture.ToVector4();
    public Vector2 Extra = new(shade, repeat ? 1f : 0f);
    public int UVLayer = texture.Index;

    public static VertexStride VertexStride { get; } = new([
        new ElementFormat(0, VertexAttribType.Float, FormatType.Vector3),
        new ElementFormat(1, VertexAttribType.Float, FormatType.Vector2),
        new ElementFormat(2, VertexAttribType.Float, FormatType.Vector4),
        new ElementFormat(3, VertexAttribType.Float, FormatType.Vector2),
        new ElementFormat(4, VertexAttribType.Int, FormatType.Default)
    ]);

    public override int GetHashCode() => HashCode.Combine(Position, BaseUV, UV, Extra, UVLayer);

    public static bool operator ==(VertexConnected left, VertexConnected right) => left.Equals(right);

    public static bool operator !=(VertexConnected left, VertexConnected right) => !left.Equals(right);

    public override bool Equals(object obj) => obj is VertexConnected other && Equals(other);

    public bool Equals(VertexConnected other) {
        return Position.Equals(other.Position) && BaseUV.Equals(other.BaseUV) && UV.Equals(other.UV) && Extra.Equals(other.Extra) && UVLayer == other.UVLayer;
    }
}