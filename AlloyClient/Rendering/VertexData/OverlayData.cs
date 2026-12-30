using System.Runtime.InteropServices;
using Alloy.Engine.Graphics.Buffers;

namespace AlloyClient.Rendering.VertexData;

public enum OverlayKind {
    Color,
    Sprite,
    Outline,
    Grid,
    Background,
    Map // the texture that's passed when drawing them
}

/// <summary> Something flat on the ground of the map editor. All positions are in tiles </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct OverlayData(OverlayKind kind, Vector4 rect, Vector4 color) : IBufferData<OverlayData> {

    public Vector4 Rect = rect; // x, y, width, height
    public Vector4 Color = color;
    public Vector4 UV; // of a sprite, or the second color of the background
    public OverlayKind Kind = kind;
    public int UVLayer;
    public float Border; // in pixels, around the rect
    public float Padding;

    public static OverlayData CreateSprite(Vector4 rect, AtlasData texture, float alpha) => new(OverlayKind.Sprite, rect, new Vector4(1, 1, 1, alpha)) {
        UV = texture.ToVector4(), UVLayer = texture.Index
    };

    public static OverlayData CreateOutline(Vector4 rect, Vector4 color, float width) => new(OverlayKind.Outline, rect, color) { Border = width };

    public readonly bool Equals(OverlayData other) => Rect == other.Rect && Color == other.Color && UV == other.UV && Kind == other.Kind && UVLayer == other.UVLayer && Border == other.Border;

    public readonly override bool Equals(object obj) => obj is OverlayData other && Equals(other);

    public readonly override int GetHashCode() => HashCode.Combine(Rect, Color, UV, Kind, UVLayer, Border);
}
