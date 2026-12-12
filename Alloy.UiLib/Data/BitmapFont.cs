using System;
using System.Collections.Generic;
using Alloy.Engine.Graphics;
using Alloy.Common.Structs;
using Alloy.ContentReader;
using Alloy.UiLib.Core;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Data;

public class BitmapFamily {

    public readonly Texture Atlas;

    public readonly Sampler Sampler;
    
    public readonly Dictionary<FontType, BitmapFont> Fonts = [];

    public readonly float PixelRange;

    public readonly float EmSize;

    /// <summary>Slot in <see cref="Rendering.FontCollection"/>, the shader picks this family's atlas by it</summary>
    internal int Index;

    public BitmapFamily(FontFamily data) {
        Atlas = data.Texture;
        Sampler = new Sampler(Atlas, TextureFilter.Linear);
        PixelRange = data.PixelRange;
        EmSize = data.EmSize;

        foreach (var kvp in data.FontData) {
            if (!Enum.TryParse(kvp.Key, out FontType type)) {
                throw new Exception($"No matching FontType value for font id : {kvp.Key}");
            }
            
            Fonts[type] = new BitmapFont(kvp.Value, this);
        }

        AddSyntheticItalic(FontType.Normal, FontType.Italic);
        AddSyntheticItalic(FontType.Bold, FontType.BoldItalic);
        AddSyntheticItalic(FontType.Bolder, FontType.BolderItalic);
    }

    /// <summary><paramref name="type"/>, or the family's Normal font when it doesn't have that variant</summary>
    public BitmapFont GetFont(FontType type) => Fonts.TryGetValue(type, out var font) ? font : Fonts[FontType.Normal];
    
    private void AddSyntheticItalic(FontType upright, FontType italic) {
        if (!Fonts.ContainsKey(italic) && Fonts.TryGetValue(upright, out var font)) {
            Fonts[italic] = new BitmapFont(font, BitmapFont.SyntheticSlant);
        }
    }

}

public class BitmapFont {

    /// <summary>Horizontal shift per px of height for synthetic italics, about 11 degrees like most obliques</summary>
    public const float SyntheticSlant = 0.2f;

    public readonly float LineHeight;
    public readonly float Ascender;
    public readonly float Descender;
    public readonly float PixelRange;
    public readonly float EmSize;
    public readonly float Slant;
    /// <summary>Family this font belongs to, its atlas holds the glyphs</summary>
    public readonly BitmapFamily Family;

    public readonly Dictionary<char, FontGlyph> Glyphs;
    public readonly Dictionary<(char, char), float> Kernings;

    public BitmapFont(FontData fontData, BitmapFamily family) {
        LineHeight = fontData.LineHeight;
        Ascender = fontData.Ascender;
        Descender = fontData.Descender;
        Glyphs = fontData.Glyphs;
        Kernings = fontData.Kernings;
        PixelRange = family.PixelRange;
        EmSize = family.EmSize;
        Family = family;
    }
    
    public BitmapFont(BitmapFont source, float slant) {
        LineHeight = source.LineHeight;
        Ascender = source.Ascender;
        Descender = source.Descender;
        Glyphs = source.Glyphs;
        Kernings = source.Kernings;
        PixelRange = source.PixelRange;
        EmSize = source.EmSize;
        Family = source.Family;
        Slant = slant;
    }

    /// <summary>
    /// Corner positions of <paramref name="glyph"/> with its pen at <paramref name="pen"/> (on the baseline), in the order
    /// tl, tr, br, bl matching the glyph's uv corners. Slanted fonts lean the corners right by their height above the baseline
    /// </summary>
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
            switch (c) {
                case '\n':
                case '\r':
                    continue;
                default:
                    if (!Glyphs.ContainsKey(c)) {
                        break;
                    }
                    
                    count++;
                    continue;
            }
        }

        return count;
    }
}

/// <summary>Glyph quad corners, tl/tr/br/bl in uv order</summary>
public readonly record struct GlyphQuad(Vector2 TopLeft, Vector2 TopRight, Vector2 BottomRight, Vector2 BottomLeft);
