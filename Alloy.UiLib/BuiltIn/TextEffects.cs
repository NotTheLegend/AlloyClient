using System;
using System.Globalization;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;

namespace Alloy.UiLib.BuiltIn;

public enum OutlineAlign {
    Inner,
    Center,
    Outer
}

public readonly record struct OutlineStyle(Color Color, float Size, OutlineAlign Align = OutlineAlign.Outer) {
    public override string ToString() => $"{RichTextParser.FormatColor(Color)} {Size.ToString(CultureInfo.InvariantCulture)} {Align.ToString().ToLowerInvariant()}";
}

public readonly record struct GlowStyle(Color Color, float Size) {
    public override string ToString() => $"{RichTextParser.FormatColor(Color)} {Size.ToString(CultureInfo.InvariantCulture)}";
}

public enum TextAlign {
    Left,
    Center,
    Right
}

public readonly record struct TextLayout(TextAlign Align = TextAlign.Left, bool WordWrap = true) {
    
    public TextLayout() : this(TextAlign.Left, true) { }
    
    internal float Offset(float boxWidth, float lineWidth) => Align switch {
        TextAlign.Center => (boxWidth - lineWidth) * 0.5f,
        TextAlign.Right => boxWidth - lineWidth,
        _ => 0f
    };
}

internal struct TextEffects(OutlineStyle outline, GlowStyle glow) {

    public OutlineStyle Outline = outline;
    public GlowStyle Glow = glow;

    public readonly Vector4 Pack(BitmapFont font, float fontSize) => Pack(Outline, Glow, font, fontSize);
    
    public static Vector4 Pack(in OutlineStyle outline, in GlowStyle glow, BitmapFont font, float fontSize) {
        var texelsPerPx = font.Family.EmSize / MathF.Max(fontSize, 1e-3f);
        var reach = MathF.Max(font.Family.PixelRange / 2f - 1f, 0f);

        var outlineWidth = outline.Color.A > 0 ? MathF.Max(outline.Size, 0f) * texelsPerPx : 0f;
        var innerShare = outline.Align switch {
            OutlineAlign.Inner => 1f,
            OutlineAlign.Center => 0.5f,
            _ => 0f
        };
        var inner = MathF.Min(outlineWidth * innerShare, reach);
        var outer = MathF.Min(outlineWidth * (1f - innerShare), reach);
        var glowWidth = glow.Color.A > 0 ? MathF.Min(MathF.Max(glow.Size, 0f) * texelsPerPx, reach - outer) : 0f;

        return new Vector4(inner, outer, MathF.Max(glowWidth, 0f), font.Family.Index); // w: family settings slot (Fonts[] in Ui.frag)
    }
}
