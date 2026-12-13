using System;
using System.Collections.Generic;
using Alloy.Engine.Graphics;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Rendering;

internal record struct FontUniform(float PixelRange, float EmSize) {
    public static FontUniform From(BitmapFamily font) => new(font.PixelRange, font.EmSize);
}

internal static class FontCollection {
    
    public const int MaxFonts = 8;

    private static readonly ILogger Logger = UiRender.LogFactory.CreateLogger(nameof(FontCollection));

    public static BitmapFamily DefaultFont { get; private set; }
    
    private static readonly Dictionary<string, BitmapFamily> Fonts = new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<BitmapFamily> Families = [];
    private static readonly List<FontUniform> UniformData = [];

    public static void Register(BitmapFamily font, FontUniform data, string name) {
        if (Fonts.ContainsKey(name)) {
            throw new ArgumentException($"A font named '{name}' is already registered", nameof(name));
        }

        if (Families.Count >= MaxFonts) {
            throw new InvalidOperationException($"Only {MaxFonts} fonts can be registered, raise MaxFonts here and in Ui.frag");
        }

        font.Index = Families.Count;

        DefaultFont ??= font;
        Fonts[name] = font;

        Families.Add(font);
        UniformData.Add(data);
        ApplyFont(font.Index);
    }

    public static void SetDefault(string name) {
        if (!Fonts.TryGetValue(name, out var font)) {
            Logger.LogWarning("No font with id of '{Name}' is registered!", name);
            return;
        }

        DefaultFont = font;
    }
    
    public static BitmapFamily Get(string name) {
        if (name is null) {
            return DefaultFont;
        }

        if (Fonts.TryGetValue(name, out var font)) {
            return font;
        }

        Logger.LogWarning("No font with id of '{Name}' is registered, using the default", name);
        return DefaultFont;
    }

    public static bool TryGet(string name, out BitmapFamily font) => Fonts.TryGetValue(name, out font);
    
    public static void SetAtlas(Sampler atlas) => UiRender.UiShader.SetValue("FontAtlas", atlas);
    
    private static void ApplyFont(int index) {
        var shader = UiRender.UiShader;
        var data = UniformData[index];
        shader.SetValue($"Fonts[{index}].PixelRange", data.PixelRange);
        shader.SetValue($"Fonts[{index}].EmSize", data.EmSize);
    }
}
