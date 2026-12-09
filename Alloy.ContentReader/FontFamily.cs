using System.Buffers;
using Alloy.Common.Structs;
using Alloy.Engine.Graphics;

namespace Alloy.ContentReader;

public class FontFamily {

    public readonly Texture Texture;

    public readonly Dictionary<string, FontData> FontData;

    public float PixelRange;
    
    public float EmSize;

    private FontFamily(Texture texture, Dictionary<string, FontData> fontData, float pixelRange, float emSize) {
        Texture = texture;
        FontData = fontData;
        PixelRange = pixelRange;
        EmSize = emSize;
    }

    internal static FontFamily Read(BinaryReader reader) {
        var length = reader.ReadInt32();
        var png = ArrayPool<byte>.Shared.Rent(length);
        reader.BaseStream.ReadExactly(png, 0, length);
        var texture = new Texture(png);
        ArrayPool<byte>.Shared.Return(png);

        var pixelRange = reader.ReadSingle();
        var emSize = reader.ReadSingle();

        var variantCount = reader.ReadInt32();
        var fontFamily = new Dictionary<string, FontData>(variantCount);

        for (var v = 0; v < variantCount; v++) {
            var name = reader.ReadString();
            var lineHeight = reader.ReadSingle();
            var ascender = reader.ReadSingle();
            var descender = reader.ReadSingle();

            var glyphCount = reader.ReadInt32();
            var glyphs = new Dictionary<char, FontGlyph>(glyphCount);
            for (var i = 0; i < glyphCount; i++) {
                var c = (char)reader.ReadUInt16();
                var advance = reader.ReadSingle();
                var pos = ReadGlyphData(reader);
                var uv = ReadGlyphData(reader);
                glyphs.Add(c, new FontGlyph(c, advance, pos, uv));
            }

            var kernCount = reader.ReadInt32();
            var kernings = new Dictionary<(char, char), float>(kernCount);
            for (var i = 0; i < kernCount; i++) {
                var c1 = (char)reader.ReadUInt16();
                var c2 = (char)reader.ReadUInt16();
                kernings.Add((c1, c2), reader.ReadSingle());
            }

            fontFamily[name] = new FontData(lineHeight, ascender, descender, glyphs, kernings);
        }

        return new FontFamily(texture, fontFamily, pixelRange, emSize);
    }

    private static GlyphData ReadGlyphData(BinaryReader reader) => new() {
        X0 = reader.ReadSingle(),
        X1 = reader.ReadSingle(),
        Y0 = reader.ReadSingle(),
        Y1 = reader.ReadSingle()
    };
}

public sealed class FontData {

    public readonly float LineHeight;
    public readonly float Ascender;
    public readonly float Descender;

    public readonly Dictionary<char, FontGlyph> Glyphs;
    public readonly Dictionary<(char, char), float> Kernings;
    
    public FontData(float lineHeight, float ascender, float descender, Dictionary<char, FontGlyph> glyphs, Dictionary<(char, char), float> kernings) {
        LineHeight = lineHeight;
        Ascender = ascender;
        Descender = descender;
        Glyphs = glyphs;
        Kernings = kernings;
    }
}