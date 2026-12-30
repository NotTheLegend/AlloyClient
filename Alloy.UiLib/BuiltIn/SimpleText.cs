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
    
    public float TextWidth { get; private set; }
    
    private float _fontScale;
    private readonly int _maxWidth;
    private readonly FontData _font;
    private readonly List<TextLine> _lines = [];
    private TextLayout _layout;
    private Color _color;
    private TextEffects _effects;
    private int _vertexCount;
    private int _maxVertexCount;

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
        
        ApplyNewSlotEffects();
        FillData();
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

    #region Caret, only for text aligned to the left

    internal int LineCount => _lines.Count;

    internal float LineHeight => _font.LineHeight * _fontScale;

    internal bool HasGlyph(char c) => _font.Glyphs.ContainsKey(c);

    /// <summary>The line that a caret before this character is in</summary>
    internal int GetLine(int index) {
        var line = _lines.Count - 1;
        while (line > 0 && _lines[line].Start > index) {
            line--;
        }

        return line;
    }

    internal int GetLineStart(int line) => _lines[line].Start;

    /// <summary>The last caret position in a line. After a wrap, the one at its end belongs to the next line</summary>
    internal int GetLineEnd(int line) {
        var end = _lines[line].End;
        return end == Text.Length || Text[end] == '\n' ? end : end - 1;
    }

    internal float GetCaretX(int index) {
        var x = 0f;
        for (var i = _lines[GetLine(index)].Start; i < index; i++) {
            x += Advance(i);
        }

        return x;
    }

    /// <summary>The caret position of a line that's closest to X</summary>
    internal int GetCaretIndex(int line, float x) {
        var index = _lines[line].Start;
        var end = GetLineEnd(line);
        while (index < end) {
            var width = Advance(index);
            if (x < width * 0.5f) {
                break;
            }

            x -= width;
            index++;
        }

        return index;
    }

    #endregion

    private void FillData() {
        using var _ = AlloyTrace.Measure(UiLibEvents.BuildText);
        BreakLines();

        var data = GetGraphicsBuffer(_vertexCount);
        var scale = _fontScale;
        var lines = CollectionsMarshal.AsSpan(_lines);

        var widest = 0f;
        for (var line = 0; line < lines.Length; line++) {
            widest = MathF.Max(widest, lines[line].Width);
        }

        TextWidth = widest;

        // Lines align inside MaxWidth, or inside the widest line without one
        var box = _maxWidth < 0 ? widest : _maxWidth;

        var baseline = _font.Ascender * scale;
        var idx = 0;
        for (var line = 0; line < lines.Length; line++) {
            var (start, end, width) = lines[line];
            var zero = new Vector2(_layout.Offset(box, width), baseline);

            for (var i = start; i < end; i++) {
                if (_font.Glyphs.TryGetValue(Text[i], out var glyph)) {
                    var uv = glyph.UV;
                    var q = _font.GetQuad(glyph, zero, scale);
                    float texIndex = _font.IndexOf(glyph);
                    
                    data[idx * 6 + 0].SetPositionUv(q.TopLeft, new Vector3(uv.TopLeft, texIndex)); //tl
                    data[idx * 6 + 1].SetPositionUv(q.TopRight, new Vector3(uv.TopRight, texIndex)); //tr
                    data[idx * 6 + 2].SetPositionUv(q.BottomRight, new Vector3(uv.BottomRight, texIndex)); //br
                    data[idx * 6 + 3].SetPositionUv(q.TopLeft, new Vector3(uv.TopLeft, texIndex)); //tl
                    data[idx * 6 + 4].SetPositionUv(q.BottomRight, new Vector3(uv.BottomRight, texIndex)); //br
                    data[idx * 6 + 5].SetPositionUv(q.BottomLeft, new Vector3(uv.BottomLeft, texIndex)); //bl
                    idx++;
                }

                zero.X += Advance(i);
            }

            baseline += _font.LineHeight * scale;
        }

        SetGraphicsBuffer();
    }
    
    private void ApplyNewSlotEffects() {
        _vertexCount = _font.GetCharCount(Text) * 6;
        if (_vertexCount <= _maxVertexCount) {
            return;
        }

        ApplyEffects(GetGraphicsBuffer(_vertexCount)[_maxVertexCount..]);
        _maxVertexCount = _vertexCount;
    }
    
    private void ApplyEffects() {
        EnsureBufferLength(_maxVertexCount);
        ApplyEffects(GetGraphicsBuffer());
        EnsureBufferLength(_vertexCount);
    }

    private void ApplyEffects(Span<VertexUi> data) {
        var extra = _effects.Pack(_font, _fontScale);
        
        foreach (ref var vertex in data) {
            vertex.ColorChannel1 = _color;
            vertex.ColorChannel2 = _effects.Outline.Color;
            vertex.ColorChannel3 = _effects.Glow.Color;
            vertex.Extra = extra;
        }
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
        ApplyNewSlotEffects();
        FillData();
    }

    public void SetColor(Color color) {
        if (color == _color) {
            return;
        }

        _color = color;
        ApplyEffects();
    }
    
    public void SetFontSize(float size) {
        if (size == _fontScale) {
            return;
        }
        
        _fontScale = size;
        FillData();
        ApplyEffects(); // the effect sizes are in font scaled units
    }

    public void LayoutStyle(TextAlign alignment) => LayoutStyle(new TextLayout(alignment));
    
    public void LayoutStyle(TextLayout layout) {
        if (layout == _layout) {
            return;
        }

        _layout = layout;
        FillData();
    }
}

/// <summary>A laid out line: chars [Start, End) of the text, Width up to its last visible character</summary>
internal readonly record struct TextLine(int Start, int End, float Width);
