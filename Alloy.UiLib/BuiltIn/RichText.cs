using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;

namespace Alloy.UiLib.BuiltIn;

/// <summary>
/// Text with inline markup:
/// <list type="bullet">
/// <item><c>%[color=0xFF00FF]</c> glyph color, <c>%[outline=0x000000]</c> outline color</item>
/// <item><c>%[symbol=name]</c> inline <see cref="DisplayObject"/> from <see cref="RegisterSymbol"/></item>
/// <item><c>%[reset]</c> back to the config colors, <c>%[stop]</c> everything after is plain text</item>
/// <item><c>%%</c> literal %, tags can be combined: <c>%[reset, color=0xFF0000]</c></item>
/// </list>
/// Font size and outline thickness apply to the whole text. Pass user input through <see cref="Escape"/>.
/// </summary>
public sealed class RichText : CompositeShape {

    private enum RenderType : int {
        Normal = 0,
        Small = 1
    }

    #region Symbols

    private static readonly Dictionary<string, Func<DisplayObject>> SymbolFactories = new(StringComparer.Ordinal);

    /// <summary>
    /// Registers a symbol usable with <c>%[symbol=name]</c>, and with <c>:name:</c> in <see cref="Escape"/> when allowed there.
    /// The factory is called once per occurrence, names are letters, digits and '_'.
    /// </summary>
    public static void RegisterSymbol(string name, Func<DisplayObject> factory) {
        ArgumentNullException.ThrowIfNull(factory);
        if (!RichTextParser.IsValidSymbolName(name)) {
            throw new ArgumentException($"Invalid symbol name '{name}', only letters, digits and '_' up to 32 chars", nameof(name));
        }

        SymbolFactories[name] = factory;
    }

    public static bool HasSymbol(string name) => name is not null && SymbolFactories.ContainsKey(name);

    /// <summary>
    /// Makes <paramref name="input"/> display as plain text inside markup.
    /// <c>:name:</c> shortcodes become symbols when the name is in <paramref name="allowedSymbols"/> and registered,
    /// so each input decides which symbols users can type.
    /// </summary>
    public static string Escape(string input, HashSet<string> allowedSymbols = null) => RichTextParser.Escape(input, allowedSymbols);

    #endregion

    public string Text { get; private set; }

    private readonly List<RichChar> _chars = [];
    private readonly List<string> _symbolNames = [];
    private readonly List<DisplayObject> _symbols = [];
    private readonly RichStyle _defaultStyle;
    private readonly BitmapFont _font;
    private readonly int _maxWidth;
    private float _fontScale;
    private float _outlineThickness;

    public RichText(TextConfig config) {
        _font = UiRender.GetFont(config.FontType);
        _fontScale = config.FontSize;
        _maxWidth = config.MaxWidth;
        _outlineThickness = _font.ValidateOutlineSize(config.OutlineThickness);
        _defaultStyle = new RichStyle(config.Color, config.OutlineColor);
        X = config.X;
        Y = config.Y;
        Alpha = config.Alpha;
        Anchor = config.Anchor;

        TextureId = TextureType.Text;

        SetMarkup(config.Text ?? string.Empty);
    }

    public void SetText(string markup) {
        markup ??= string.Empty;
        if (markup == Text) {
            return;
        }

        SetMarkup(markup);
    }

    public void SetFontSize(float size) {
        if (size == _fontScale) {
            return;
        }

        _fontScale = size;
        FitSymbols();
        Layout();
    }

    public void SetOutlineSize(float size) {
        _outlineThickness = _font.ValidateOutlineSize(size);
        Extra1.X = _outlineThickness;
    }

    private void SetMarkup(string markup) {
        Text = markup;
        RichTextParser.Parse(markup, _defaultStyle, _chars, _symbolNames);
        RebuildSymbols();
        Layout();
    }

    private void RebuildSymbols() {
        foreach (var symbol in _symbols) {
            RemoveChild(symbol);
        }
        _symbols.Clear();

        foreach (var name in _symbolNames) {
            _symbols.Add(AddChild(SymbolFactories[name]()));
        }

        FitSymbols();
    }

    /// <summary>Scales symbols uniformly to the em height</summary>
    private void FitSymbols() {
        var emHeight = _font.GetEmHeight(_fontScale);
        foreach (var symbol in _symbols) {
            symbol.Scale = Vector2.One;
            var height = symbol.Height;
            if (height > 0) {
                var scale = emHeight / height;
                symbol.Scale = new Vector2(scale, scale);
            }
        }
    }

    private float Advance(Span<RichChar> chars, int i) {
        ref var rc = ref chars[i];
        if (rc.IsSymbol) {
            return _symbols[rc.Symbol].Width;
        }

        var next = i + 1 < chars.Length && !chars[i + 1].IsSymbol ? chars[i + 1].Char : '\0';
        return _font.GetCharWidth(_fontScale, rc.Char, next);
    }

    private void Layout() {
        var chars = CollectionsMarshal.AsSpan(_chars);
        var scale = _fontScale;
        var lineHeight = _font.LineHeight * scale;
        var ascender = _font.Ascender * scale;
        var emHeight = _font.GetEmHeight(_fontScale);

        // Pass 1: line breaks, wrap at the last space of the line or mid word if there is none
        var x = 0f;
        var lineStart = 0;
        var lastSpace = -1;
        var glyphCount = 0;
        for (var i = 0; i < chars.Length; i++) {
            ref var rc = ref chars[i];
            rc.BreakBefore = false;

            if (rc.Char == '\n') {
                x = 0f;
                lineStart = i + 1;
                lastSpace = -1;
                continue;
            }

            if (!rc.IsSymbol && _font.Glyphs.ContainsKey(rc.Char)) {
                glyphCount++;
            }

            var width = Advance(chars, i);
            if (_maxWidth > -1 && x + width > _maxWidth && i > lineStart) {
                var start = lastSpace >= lineStart ? lastSpace + 1 : i;
                chars[start].BreakBefore = true;
                lineStart = start;
                lastSpace = -1;

                x = 0f;
                for (var j = start; j < i; j++) {
                    x += Advance(chars, j);
                }
            }

            if (rc.Char == ' ') {
                lastSpace = i;
            }

            x += width;
        }

        // Pass 2: glyph quads and symbol positions
        var data = GetGraphicsBuffer(glyphCount * 6);
        var zero = new Vector2(0f, ascender);
        var idx = 0;
        for (var i = 0; i < chars.Length; i++) {
            ref var rc = ref chars[i];

            if (rc.BreakBefore || rc.Char == '\n') {
                zero.X = 0f;
                zero.Y += lineHeight;
                if (rc.Char == '\n') {
                    continue;
                }
            }

            if (rc.IsSymbol) {
                var symbol = _symbols[rc.Symbol];
                symbol.X = (int)zero.X;
                symbol.Y = (int)(zero.Y - ascender + (emHeight - symbol.Height) * 0.5f); // centered on the glyph box
                zero.X += symbol.Width;
                continue;
            }

            if (!_font.Glyphs.TryGetValue(rc.Char, out var glyph)) {
                continue;
            }

            var uv = glyph.UV;
            var pos = glyph.Position;
            var color = rc.Style.Color;
            var outline = rc.Style.Outline;
            var x0 = zero.X + pos.X0 * scale;
            var x1 = zero.X + pos.X1 * scale;
            var y0 = zero.Y - pos.Y0 * scale;
            var y1 = zero.Y - pos.Y1 * scale;

            var quad = data.Slice(idx * 6, 6);
            quad[0] = new VertexUi(new Vector2(x0, y0), new Vector2(uv.X0, uv.Y0), color) { ColorChannel2 = outline }; //tl
            quad[1] = new VertexUi(new Vector2(x1, y0), new Vector2(uv.X1, uv.Y0), color) { ColorChannel2 = outline }; //tr
            quad[2] = new VertexUi(new Vector2(x1, y1), new Vector2(uv.X1, uv.Y1), color) { ColorChannel2 = outline }; //br
            quad[3] = quad[0];                                                                                         //tl
            quad[4] = quad[2];                                                                                         //br
            quad[5] = new VertexUi(new Vector2(x0, y1), new Vector2(uv.X0, uv.Y1), color) { ColorChannel2 = outline }; //bl
            idx++;

            zero.X += Advance(chars, i);
        }

        SetGraphicsBuffer();

        Extra1.X = _outlineThickness;
        Extra1.Y = (int)(_fontScale < 16 ? RenderType.Small : RenderType.Normal);
    }
}
