using System;
using System.Collections.Generic;
using System.Text;
using Alloy.Engine.Graphics;
using Alloy.Common.Structs;
using Alloy.ContentReader;
using Alloy.UiLib.Core;

namespace Alloy.UiLib.Data;

public class BitmapFamily {

    public readonly Texture Atlas;

    public readonly Sampler Sampler;
    
    public readonly Dictionary<FontType, BitmapFont> Fonts = [];

    public readonly float PixelRange;

    public readonly float EmSize;

    public BitmapFamily(FontFamily data) {
        Atlas = data.Texture;
        Sampler = new Sampler(Atlas, TextureFilter.Linear);

        foreach (var kvp in data.FontData) {
            if (!Enum.TryParse(kvp.Key, out FontType type)) {
                throw new Exception($"No matching FontType value for font id : {kvp.Key}");
            }
            
            Fonts[type] = new BitmapFont(kvp.Value, data.PixelRange);
        }

        PixelRange = data.PixelRange;
        EmSize = data.EmSize;
    }

}

public class BitmapFont {

    public readonly float LineHeight;
    public readonly float Ascender;
    public readonly float Descender;
    public readonly float PixelRange;

    public readonly Dictionary<char, FontGlyph> Glyphs;
    public readonly Dictionary<(char, char), float> Kernings;

    public BitmapFont(FontData fontData, float range) {
        LineHeight = fontData.LineHeight;
        Ascender = fontData.Ascender;
        Descender = fontData.Descender;
        Glyphs = fontData.Glyphs;
        Kernings = fontData.Kernings;
        PixelRange = range;
    }

    //todo do this better
    public float ValidateOutlineSize(float size) {
        return 2 * Math.Max(Math.Min(size, PixelRange / 2f), 0f);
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