using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using OpenTK.Mathematics;

namespace Alloy.UiLib.BuiltIn;

public struct TextConfig {
    public string Text = "";
    public float FontSize = 1f;
    public FontType FontType = FontType.Normal;
    public string Font = null;
    public int X = 0;
    public int Y = 0;
    public int MaxWidth = -1;
    public TextLayout Layout = new();
    public Color Color = Color.White;
    public OutlineStyle OutlineStyle = new(Color.Black, 0);
    public GlowStyle GlowStyle = new(Color.Black, 0);
    public float Alpha = 1.0f;
    public UiAnchor Anchor = UiAnchor.None;

    public TextConfig() { }
}

public sealed class SimpleText : Shape {

    public string Text { get; private set; }
    
    private float _fontScale;
    private readonly int _maxWidth;
    private readonly FontData _font;
    private readonly List<TextLine> _lines = [];
    private TextLayout _layout;
    private Color _color;
    private TextEffects _effects;

    public SimpleText(TextConfig config) {
        Text = config.Text;
        _fontScale = config.FontSize;
        _font = UiRender.GetFont(config.Font, config.FontType);
        _maxWidth = config.MaxWidth;
        _layout = config.Layout;
        X = config.X;
        Y = config.Y;
        Alpha = config.Alpha;
        _effects = new TextEffects(config.OutlineStyle, config.GlowStyle);
        _color = config.Color;
        Anchor = config.Anchor;

        TextureId = TextureType.Text;
        
        Rebuild();
    }

    /// <summary>
    /// Line breaks: '\n', and with word wrap the last space before MaxWidth (mid word when a word is longer than a line)
    /// </summary>
    private void BreakLines() {
        _lines.Clear();
        var text = Text;
        var wrap = _layout.WordWrap && _maxWidth > -1;
        var lineStart = 0;
        var lastSpace = -1;
        var x = 0f;
        for (var i = 0; i < text.Length; i++) {
            var c = text[i];
            if (c == '\n') {
                AddLine(lineStart, i);
                lineStart = i + 1;
                lastSpace = -1;
                x = 0f;
                continue;
            }

            var width = Advance(i);
            if (wrap && x + width > _maxWidth && i > lineStart) {
                var start = lastSpace >= lineStart ? lastSpace + 1 : i;
                AddLine(lineStart, start);
                lineStart = start;
                lastSpace = -1;

                x = 0f;
                for (var j = start; j < i; j++) {
                    x += Advance(j);
                }
            }

            if (c == ' ') {
                lastSpace = i;
            }

            x += width;
        }

        AddLine(lineStart, text.Length);
    }

    /// <summary>Width up to the last visible character, the space a wrap leaves at the end doesn't count for alignment</summary>
    private void AddLine(int start, int end) {
        var x = 0f;
        var width = 0f;
        for (var i = start; i < end; i++) {
            x += Advance(i);
            if (Text[i] is not (' ' or '\r')) {
                width = x;
            }
        }

        _lines.Add(new TextLine(start, end, width));
    }

    private float Advance(int i) => _font.GetCharWidth(_fontScale, Text[i], i + 1 < Text.Length ? Text[i + 1] : '\0');

    private void FillData() {
        BreakLines();

        var data = GetGraphicsBuffer(_font.GetCharCount(Text) * 6);
        var scale = _fontScale;
        var lines = CollectionsMarshal.AsSpan(_lines);

        // Lines align inside MaxWidth, or inside the widest line without one
        var box = (float)_maxWidth;
        if (_maxWidth < 0) {
            box = 0f;
            for (var line = 0; line < lines.Length; line++) {
                box = MathF.Max(box, lines[line].Width);
            }
        }

        // Fresh buffer slots aren't styled yet, so each glyph gets its colors with its position, the setters below only rewrite the whole buffer on a change
        var outline = _effects.Outline.Color;
        var glow = _effects.Glow.Color;
        var extra = _effects.Pack(_font, scale);

        var baseline = _font.Ascender * scale;
        var idx = 0;
        for (var line = 0; line < lines.Length; line++) {
            var (start, end, width) = lines[line];
            var zero = new Vector2(_layout.Offset(box, width), baseline);

            for (var i = start; i < end; i++) {
                if (_font.Glyphs.TryGetValue(Text[i], out var glyph)) {
                    var uv = glyph.UV;
                    var q = _font.GetQuad(glyph, zero, scale);
                    float layer = _font.LayerOf(glyph); // page in the font texture array

                    var quad = data.Slice(idx * 6, 6);
                    quad[0].SetPositionUv(q.TopLeft, new Vector3(uv.X0, uv.Y0, layer)); //tl
                    quad[1].SetPositionUv(q.TopRight, new Vector3(uv.X1, uv.Y0, layer)); //tr
                    quad[2].SetPositionUv(q.BottomRight, new Vector3(uv.X1, uv.Y1, layer)); //br
                    quad[5].SetPositionUv(q.BottomLeft, new Vector3(uv.X0, uv.Y1, layer)); //bl
                    foreach (ref var vertex in quad) { // todo: do same at TextInput
                        vertex.ColorChannel1 = _color;
                        vertex.ColorChannel2 = outline;
                        vertex.ColorChannel3 = glow;
                        vertex.Extra = extra;
                    }
                    quad[3] = quad[0]; //tl
                    quad[4] = quad[2]; //br
                    idx++;
                }

                zero.X += Advance(i);
            }

            baseline += _font.LineHeight * scale;
        }

        SetGraphicsBuffer();
    }

    private void Rebuild() => FillData();

    private void ApplyEffects() {
        SetColorChannel2(_effects.Outline.Color);
        SetColorChannel3(_effects.Glow.Color);
        SetVertexExtra(_effects.Pack(_font, _fontScale));
    }
    
    public void OutlineStyle(OutlineStyle style) {
        if (style == _effects.Outline) {
            return;
        }

        _effects.Outline = style;
        ApplyEffects();
    }
    
    public void GlowStyle(GlowStyle style) {
        if (style == _effects.Glow) {
            return;
        }

        _effects.Glow = style;
        ApplyEffects();
    }

    public void SetText(string text) {
        if (text == Text) {
            return;
        }
        
        Text = text;
        Rebuild();
    }

    public void SetColor(Color color) {
        if (color == _color) {
            return;
        }

        SetColorChannel1(_color = color);
    }
    
    public void SetFontSize(float size) {
        if (size == _fontScale) {
            return;
        }
        
        _fontScale = size;
        Rebuild();
    }

    public void LayoutStyle(TextAlign alignment) => LayoutStyle(new TextLayout(alignment));
    
    public void LayoutStyle(TextLayout layout) {
        if (layout == _layout) {
            return;
        }

        _layout = layout;
        Rebuild();
    }
}

/// <summary>A laid out line: chars [Start, End) of the text, Width up to its last visible character</summary>
internal readonly record struct TextLine(int Start, int End, float Width);
