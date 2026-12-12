using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.Engine.Graphics;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Rendering;

internal record struct FontUniform(float PixelRange, Vector2 TextureSize, float EmSize) {
    public static FontUniform From(BitmapFamily font) => new(font.PixelRange, new Vector2(font.Atlas.Width, font.Atlas.Height), font.EmSize);
}

internal static class FontCollection {
    
    public const int MaxFonts = 8;

    private static readonly ILogger Logger = UiRender.LogFactory.CreateLogger(nameof(FontCollection));

    public static BitmapFamily DefaultFont { get; private set; }

    private static readonly Dictionary<string, BitmapFamily> Fonts = [];
    private static readonly List<Sampler> Samplers = [];
    private static readonly List<FontUniform> UniformData = [];

    public static void Register(BitmapFamily font, FontUniform data, string name) {
        if (Fonts.ContainsKey(name)) {
            throw new ArgumentException($"A font named '{name}' is already registered", nameof(name));
        }

        if (Samplers.Count >= MaxFonts) {
            throw new InvalidOperationException($"Only {MaxFonts} fonts can be registered, raise MaxFonts here and in Ui.frag");
        }

        font.Index = Samplers.Count;

        DefaultFont ??= font;
        Fonts[name] = font;

        Samplers.Add(font.Sampler);
        UniformData.Add(data);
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
    
    public static void ApplyToShader() {
        var shader = UiRender.UiShader;
        shader.SetValues("FontTextures", CollectionsMarshal.AsSpan(Samplers));
        
        for (var i = 0; i < UniformData.Count; i++) {
            var data = UniformData[i];
            shader.SetValue($"Fonts[{i}].PixelRange", data.PixelRange);
            shader.SetValue($"Fonts[{i}].TextureSize", data.TextureSize);
            shader.SetValue($"Fonts[{i}].EmSize", data.EmSize);
        }
    }
}
