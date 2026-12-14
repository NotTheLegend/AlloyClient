using OpenTK.Mathematics;

namespace Alloy.Content;

public readonly record struct FontGlyph(char Character, float Advance, GlyphData Position, int TextureIndex, GlyphData UV);

public readonly record struct GlyphData(float X0, float X1, float Y0, float Y1) {
    public Vector2 TopLeft => new(X0, Y0);
    public Vector2 TopRight => new(X1, Y0);
    public Vector2 BottomLeft => new(X0, Y1);
    public Vector2 BottomRight => new(X1, Y1);

    public Vector4 ToVector4() {
        return new Vector4(X0, Y0, X1 - X0, Y1 - Y0);
    }
}
