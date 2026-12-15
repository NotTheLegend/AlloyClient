using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;
using OpenTK.Graphics.OpenGL;

namespace AlloyClient.Rendering.VertexData;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct VertexBase(Vector3 position, Vector2 textureCoordinate, Vector3 normal) : IVertexData<VertexBase> {
    public Vector3 Position = position;
    public Vector2 UV = textureCoordinate;
    public Vector3 Normal = normal;

    public static VertexStride VertexStride { get; } = new([
        new ElementFormat(0, VertexAttribType.Float, FormatType.Vector3),
        new ElementFormat(1, VertexAttribType.Float, FormatType.Vector2),
        new ElementFormat(6, VertexAttribType.Float, FormatType.Vector3) // 2 to 5 are VertexModel
    ]);

    public override int GetHashCode() {
        return HashCode.Combine(Position, UV, Normal);
    }

    public override string ToString() {
        return "{{Position:" + Position + " TextureCoordinate:" + UV + " Normal:" + Normal + "}}";
    }

    public static bool operator ==(VertexBase left, VertexBase right) {
        return left.Position == right.Position && left.UV == right.UV && left.Normal == right.Normal;
    }

    public static bool operator !=(VertexBase left, VertexBase right) {
        return !(left == right);
    }

    public override bool Equals(object obj) {
        return obj != null && !(obj.GetType() != GetType()) && this == (VertexBase)obj;
    }

    public bool Equals(VertexBase other) {
        return Position.Equals(other.Position) && UV.Equals(other.UV) && Normal.Equals(other.Normal);
    }
}