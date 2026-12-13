using System;
using System.Collections.Generic;
using Alloy.Engine.Graphics;
using Alloy.Common.Structs;
using Alloy.ContentReader;
using Alloy.UiLib.Core;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Data;

public class BitmapFamily {
    
    public readonly FontFamily Data;
    public readonly Dictionary<FontType, BitmapFont> Fonts = [];
    public float PixelRange => Data.PixelRange;
    public float EmSize => Data.EmSize;
    
    internal int Index;
    
    public BitmapFamily(FontFamily data) {
        Data = data;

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
    
    public BitmapFont GetFont(FontType type) => Fonts.TryGetValue(type, out var font) ? font : Fonts[FontType.Normal];
    
    private void AddSyntheticItalic(FontType upright, FontType italic) {
        if (!Fonts.ContainsKey(italic) && Fonts.TryGetValue(upright, out var font)) {
            Fonts[italic] = new BitmapFont(font.Data, this, BitmapFont.SyntheticSlant);
        }
    }

}

public class BitmapFont {

    public const float SyntheticSlant = 0.2f;
    public readonly FontData Data;
    public readonly BitmapFamily Family;
    public readonly float Slant;

    public float LineHeight => Data.LineHeight;
    public float Ascender => Data.Ascender;
    public float Descender => Data.Descender;
    public Dictionary<char, FontGlyph> Glyphs => Data.Glyphs;
    public Dictionary<(char, char), float> Kernings => Data.Kernings;

    public BitmapFont(FontData data, BitmapFamily family, float slant = 0f) {
        Data = data;
        Family = family;
        Slant = slant;
    }
    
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
    
    public uint LayerOf(in FontGlyph glyph) => (uint) glyph.Page;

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

public readonly record struct GlyphQuad(Vector2 TopLeft, Vector2 TopRight, Vector2 BottomRight, Vector2 BottomLeft);
