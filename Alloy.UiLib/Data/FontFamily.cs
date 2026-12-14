using System;
using System.Collections.Generic;
using Alloy.Content;
using Alloy.UiLib.Core;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Data;

public class FontFamily {

    public readonly string Name;
    public readonly Dictionary<FontType, FontData> Fonts = [];
    public readonly float PixelRange;
    public readonly float EmSize;
    
    internal int Index;

    private FontFamily(string name, float pixelRange, float emSize) {
        Name = name;
        PixelRange = pixelRange;
        EmSize = emSize;
    }

    public FontData GetFont(FontType type) => Fonts.TryGetValue(type, out var font) ? font : Fonts[FontType.Normal];

    public static FontFamily FromData(FontFamilyData data) {
        var family = new FontFamily(data.Name, data.PixelRange, data.EmSize);
        foreach (var variant in data.Variants) {
            family.AddVariant(variant);
        }

        family.AddSyntheticItalic(FontType.Normal, FontType.Italic);
        family.AddSyntheticItalic(FontType.Bold, FontType.BoldItalic);
        return family;
    }

    private void AddSyntheticItalic(FontType upright, FontType italic) {
        if (!Fonts.ContainsKey(italic) && Fonts.TryGetValue(upright, out var font)) {
            Fonts[italic] = font.WithSlant(FontData.SyntheticSlant);
        }
    }

    private void AddVariant(FontVariantData variant) {
        var glyphs = new Dictionary<char, FontGlyph>(variant.Glyphs.Length);
        foreach (var glyph in variant.Glyphs) {
            glyphs.Add(glyph.Character, glyph);
        }

        var kernings = new Dictionary<(char, char), float>(variant.Kernings.Length);
        foreach (var kern in variant.Kernings) {
            kernings.Add((kern.First, kern.Second), kern.Advance);
        }

        Fonts[(FontType) variant.Type] = new FontData(this, variant.LineHeight, variant.Ascender, variant.Descender, glyphs, kernings);
    }
}

public sealed class FontData {

    public const float SyntheticSlant = 0.2f;

    public readonly FontFamily Family;
    public readonly float LineHeight;
    public readonly float Ascender;
    public readonly float Descender;
    public readonly Dictionary<char, FontGlyph> Glyphs;
    public readonly Dictionary<(char, char), float> Kernings;
    /// <summary> Horizontal shear per unit of height, non zero for synthetic italics </summary>
    public readonly float Slant;

    internal FontData(FontFamily family, float lineHeight, float ascender, float descender, Dictionary<char, FontGlyph> glyphs, Dictionary<(char, char), float> kernings, float slant = 0f) {
        Family = family;
        LineHeight = lineHeight;
        Ascender = ascender;
        Descender = descender;
        Glyphs = glyphs;
        Kernings = kernings;
        Slant = slant;
    }
    
    internal FontData WithSlant(float slant) => new(Family, LineHeight, Ascender, Descender, Glyphs, Kernings, slant);

    public GlyphQuad GetQuad(in FontGlyph glyph, Vector2 pen, float scale) {
        var pos = glyph.Position;
        var x0 = pen.X + pos.X0 * scale;
        var x1 = pen.X + pos.X1 * scale;
        var y0 = pen.Y - pos.Y0 * scale;
        var y1 = pen.Y - pos.Y1 * scale;
        var shift0 = Slant * (pen.Y - y0); // y grows downwards, so above the baseline shifts right
        var shift1 = Slant * (pen.Y - y1);
        return new GlyphQuad(new Vector2(x0 + shift0, y0), new Vector2(x1 + shift0, y0), new Vector2(x1 + shift1, y1), new Vector2(x0 + shift1, y1));
    }

    public uint LayerOf(in FontGlyph glyph) => (uint) glyph.TextureIndex;

    public float GetEmHeight(float scale) => (MathF.Abs(Ascender) + MathF.Abs(Descender)) * scale;

    public float GetCharWidth(float scale, char c, char next = '\0') {
        if (c is '\n' or '\r' || !Glyphs.TryGetValue(c, out var glyph)) {
            return 0f;
        }

        var width = glyph.Advance;
        if (next != '\0' && Kernings.TryGetValue((c, next), out var kern)) {
            width += kern;
        }

        return width * scale;
    }

    public int GetCharCount(string text) {
        var count = 0;
        foreach (var c in text) {
            if (c is '\n' or '\r' || !Glyphs.ContainsKey(c)) {
                continue;
            }

            count++;
        }

        return count;
    }
}

public readonly record struct GlyphQuad(Vector2 TopLeft, Vector2 TopRight, Vector2 BottomRight, Vector2 BottomLeft);
