using Alloy.Common;
using Alloy.Common.Structs;
using Alloy.Engine.Graphics;
using ReFuel.Stb;

namespace Alloy.ContentReader;

public class FontAtlas {

    public static readonly int Padding = 1;
    public static readonly int AtlasSize = 2048;
    
    public readonly TextureArray Textures;
    private readonly Dictionary<string, FontFamily> _families;
    
    public IReadOnlyDictionary<string, FontFamily> Families => _families;

    private FontAtlas(TextureArray textures, Dictionary<string, FontFamily> families) {
        Textures = textures;
        _families = families;
    }

    public FontFamily GetFont(string name) => _families.TryGetValue(name, out var family) ? family : throw new KeyNotFoundException($"No font family '{name}' in the font atlas, it has: {string.Join(", ", _families.Keys)}");

    public bool TryGetFont(string name, out FontFamily family) => _families.TryGetValue(name, out family);
    
    internal static FontAtlas Read(BinaryReader reader) {
        var size = reader.ReadInt32();
        var sheetCount = reader.ReadInt32();
        var textures = new TextureArray(size, size, sheetCount);
        for (var i = 0; i < sheetCount; i++) {
            var png = reader.ReadBytes(reader.ReadInt32());
            using var image = StbImage.Load(png, StbiImageFormat.Rgba);
            if (image.Width != size || image.Height != size) {
                throw new InvalidDataException($"Font sheet {i} is {image.Width}x{image.Height}, expected {size}");
            }

            textures.SetLayer(i, image.AsSpan<Color>());
        }

        var familyCount = reader.ReadInt32();
        var families = new Dictionary<string, FontFamily>(familyCount, StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < familyCount; i++) {
            var family = FontFamily.Read(reader);
            families[family.Name] = family;
        }

        return new FontAtlas(textures, families);
    }
}

public class FontFamily {

    public readonly string Name;
    public readonly Dictionary<string, FontData> FontData;
    public readonly float PixelRange;
    public readonly float EmSize;

    private FontFamily(string name, Dictionary<string, FontData> fontData, float pixelRange, float emSize) {
        Name = name;
        FontData = fontData;
        PixelRange = pixelRange;
        EmSize = emSize;
    }
    
    internal static FontFamily Read(BinaryReader reader) {
        var name = reader.ReadString();
        var pixelRange = reader.ReadSingle();
        var emSize = reader.ReadSingle();
        return new FontFamily(name, ReadVariants(reader), pixelRange, emSize);
    }
    
    private static Dictionary<string, FontData> ReadVariants(BinaryReader reader) {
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
                var page = reader.ReadInt32();
                var uv = ReadGlyphData(reader);
                glyphs.Add(c, new FontGlyph(c, advance, pos, page, uv));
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

        return fontFamily;
    }

    private static GlyphData ReadGlyphData(BinaryReader reader) => new() {
        X0 = reader.ReadSingle(),
        X1 = reader.ReadSingle(),
        Y0 = reader.ReadSingle(),
        Y1 = reader.ReadSingle()
    };
}

public sealed class FontData(float lineHeight, float ascender, float descender, Dictionary<char, FontGlyph> glyphs, Dictionary<(char, char), float> kernings) {
    public readonly float LineHeight = lineHeight;
    public readonly float Ascender = ascender;
    public readonly float Descender = descender;
    public readonly Dictionary<char, FontGlyph> Glyphs = glyphs;
    public readonly Dictionary<(char, char), float> Kernings = kernings;
}