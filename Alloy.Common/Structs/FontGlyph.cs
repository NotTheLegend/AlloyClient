using OpenTK.Mathematics;

namespace Alloy.Common.Structs;

public struct FontGlyph {
    public char Character;
    public float Advance;

    public GlyphData Position;
    public GlyphData UV;
    public int Page;

    public FontGlyph(char character, float advance, GlyphData position, int page, GlyphData uv) {
        Character = character;
        Advance = advance;
        Position = position;
        Page = page;
        UV = uv;
    }
}

public struct GlyphData {
    public float X0;
    public float X1;
    public float Y0;
    public float Y1;

    public Vector4 ToVector4() {
        return new Vector4(X0, Y0, X1 - X0, Y1 - Y0);
    }
}