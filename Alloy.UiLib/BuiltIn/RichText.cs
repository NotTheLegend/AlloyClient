using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;

namespace Alloy.UiLib.BuiltIn;

/// <summary>
/// Text with inline markup:
/// <list type="bullet">
/// <item><c>%[color=0xFF00FF]</c> glyph color, <c>%[outline=0x000000]</c> outline color, <c>%[glow=0xFFFF00]</c> glow color</item>
/// <item><c>%[outlineSize=2, outlineAlign=inner]</c> outline px and inner/center/outer, <c>%[glowSize=6]</c> glow px</item>
/// <item><c>%[symbol=name]</c> inline <see cref="DisplayObject"/> from <see cref="RegisterSymbol"/></item>
/// <item><c>%[reset]</c> back to the config style, <c>%[stop]</c> everything after is plain text</item>
/// <item><c>%[size=24]</c> font size in px, lines grow to fit their largest character</item>
/// <item><c>%[font=name]</c> font family registered with <see cref="UiRender.RegisterFont"/></item>
/// <item><c>%[style=italic]</c> font variant (normal, bold, bolder, italic, bolditalic, bolderitalic), italics are slanted when the font has none</item>
/// <item><c>%%</c> literal %, tags can be combined: <c>%[reset, color=0xFF0000]</c></item>
/// </list>
/// The config font size is the default. <see cref="OutlineStyle"/> and <see cref="GlowStyle"/> set the outline/glow defaults,
/// tags change them per character (an outline or glow only shows with both a size and a visible colour). Pass user input through <see cref="Escape"/>.
/// </summary>
public sealed class RichText : CompositeShape {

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
    private readonly List<float> _lineScales = []; // font size of each laid out line
    private readonly List<float> _lineWidths = []; // width of each laid out line up to its last visible character
    private TextLayout _layout;
    private RichStyle _defaultStyle;
    private readonly BitmapFont _font;
    private readonly FontType _fontType;
    private readonly int _maxWidth;
    private float _fontScale;
    private TextEffects _effects;

    public RichText(TextConfig config) {
        _font = UiRender.GetFont(config.Font, config.FontType);
        _fontType = config.FontType;
        _fontScale = config.FontSize;
        _maxWidth = config.MaxWidth;
        _layout = config.Layout;
        _effects = new TextEffects(config.OutlineStyle, config.GlowStyle);
        _defaultStyle = new RichStyle(config.Color, _effects);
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

    /// <summary>Line alignment and word wrap, see <see cref="TextLayout"/></summary>
    public void LayoutStyle(TextLayout layout) {
        if (layout == _layout) {
            return;
        }

        _layout = layout;
        Layout();
    }

    /// <summary>Same as <see cref="LayoutStyle(TextLayout)"/></summary>
    public void LayoutStyle(TextAlign align, bool wordWrap = true) => LayoutStyle(new TextLayout(align, wordWrap));

    public void SetFontSize(float size) {
        if (size == _fontScale) {
            return;
        }

        _fontScale = size;
        FitSymbols();
        Layout();
    }

    /// <summary>
    /// Outline <paramref name="size"/> local px wide around the glyphs, <see cref="OutlineAlign.Outer"/> grows the text,
    /// <see cref="OutlineAlign.Inner"/> eats into it. <paramref name="color"/> is the default, <c>%[outline=..., outlineSize=..., outlineAlign=...]</c> overrides it
    /// </summary>
    public void OutlineStyle(Color color, float size, OutlineAlign align = OutlineAlign.Outer) => OutlineStyle(new OutlineStyle(color, size, align));

    /// <summary>
    /// Glow fading out over <paramref name="size"/> local px from the outline (or glyph edge).
    /// <paramref name="color"/> is the default, <c>%[glow=..., glowSize=...]</c> overrides it
    /// </summary>
    public void GlowStyle(Color color, float size) => GlowStyle(new GlowStyle(color, size));

    /// <summary>Same as <see cref="OutlineStyle(Color, float, OutlineAlign)"/></summary>
    public void OutlineStyle(OutlineStyle style) {
        _effects.Outline = style;
        RestyleDefaults();
    }

    /// <summary>Same as <see cref="GlowStyle(Color, float)"/></summary>
    public void GlowStyle(GlowStyle style) {
        _effects.Glow = style;
        RestyleDefaults();
    }

    /// <summary>Defaults are baked into each character by the parser, so a new default re-parses</summary>
    private void RestyleDefaults() {
        _defaultStyle = new RichStyle(_defaultStyle.Color, _effects);
        SetMarkup(Text);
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

    /// <summary>Font of a character: its <c>font=</c> family and <c>style=</c> variant, each falling back to the text's own</summary>
    private BitmapFont FontOf(in RichChar rc) {
        ref readonly var style = ref rc.Style;
        if (style.Family is null && style.Font < 0) {
            return _font;
        }

        var family = style.Family ?? _font.Family;
        return family.GetFont(style.Font >= 0 ? (FontType)style.Font : _fontType);
    }

    /// <summary>Font size of a character: its <c>size=</c> tag, or the text's font size</summary>
    private float ScaleOf(in RichChar rc) => rc.Style.Size > 0f ? rc.Style.Size : _fontScale;

    /// <summary>Scales symbols uniformly to the em height of their own font size</summary>
    private void FitSymbols() {
        foreach (var rc in _chars) {
            if (!rc.IsSymbol) {
                continue;
            }

            var symbol = _symbols[rc.Symbol];
            symbol.Scale = Vector2.One;
            var height = symbol.Height;
            if (height > 0) {
                var scale = _font.GetEmHeight(ScaleOf(rc)) / height;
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
        return FontOf(rc).GetCharWidth(ScaleOf(rc), rc.Char, next);
    }

    private void EndLine(float scale, float width) {
        _lineScales.Add(scale);
        _lineWidths.Add(width);
    }

    private void Layout() {
        var chars = CollectionsMarshal.AsSpan(_chars);

        // Pass 1: line breaks, wrap at the last space of the line or mid word if there is none
        var wrap = _layout.WordWrap && _maxWidth > -1;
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

            if (!rc.IsSymbol && FontOf(rc).Glyphs.ContainsKey(rc.Char)) {
                glyphCount++;
            }

            var width = Advance(chars, i);
            if (wrap && x + width > _maxWidth && i > lineStart) {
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

        // Pass 2: each line is as tall as its largest character, a '\n' counts for its own line (so empty lines can be sized).
        // Widths stop at the last visible character, the space a wrap leaves at the end doesn't count for alignment
        _lineScales.Clear();
        _lineWidths.Clear();
        var lineScale = 0f;
        var lineX = 0f;
        var lineWidth = 0f;
        for (var i = 0; i < chars.Length; i++) {
            ref var rc = ref chars[i];
            if (rc.BreakBefore) {
                EndLine(lineScale > 0f ? lineScale : _fontScale, lineWidth);
                lineScale = lineX = lineWidth = 0f;
            }

            lineScale = MathF.Max(lineScale, ScaleOf(rc));
            if (rc.Char == '\n') {
                EndLine(lineScale, lineWidth);
                lineScale = lineX = lineWidth = 0f;
                continue;
            }

            lineX += Advance(chars, i);
            if (rc.IsSymbol || rc.Char != ' ') {
                lineWidth = lineX;
            }
        }
        EndLine(lineScale > 0f ? lineScale : _fontScale, lineWidth);

        // Lines align inside MaxWidth, or inside the widest line without one
        var box = (float)_maxWidth;
        if (_maxWidth < 0) {
            box = 0f;
            foreach (var width in _lineWidths) {
                box = MathF.Max(box, width);
            }
        }

        // Pass 3: glyph quads and symbol positions, every character sits on its line's baseline
        var data = GetGraphicsBuffer(glyphCount * 6);
        var line = 0;
        var lineTop = 0f;
        var zero = new Vector2(_layout.Offset(box, _lineWidths[0]), _font.Ascender * _lineScales[0]);
        var idx = 0;
        for (var i = 0; i < chars.Length; i++) {
            ref var rc = ref chars[i];

            if (rc.BreakBefore || rc.Char == '\n') {
                lineTop += _font.LineHeight * _lineScales[line];
                line++;
                zero = new Vector2(_layout.Offset(box, _lineWidths[line]), lineTop + _font.Ascender * _lineScales[line]);
                if (rc.Char == '\n') {
                    continue;
                }
            }

            var scale = ScaleOf(rc);

            if (rc.IsSymbol) {
                var symbol = _symbols[rc.Symbol];
                symbol.X = (int)zero.X;
                symbol.Y = (int)(zero.Y - _font.Ascender * scale + (_font.GetEmHeight(scale) - symbol.Height) * 0.5f); // centered on its em box
                zero.X += symbol.Width;
                continue;
            }

            var font = FontOf(rc);
            if (!font.Glyphs.TryGetValue(rc.Char, out var glyph)) {
                continue;
            }

            var uv = glyph.UV;
            ref readonly var style = ref rc.Style;
            var color = style.Color;
            var outline = style.Outline.Color;
            var glow = style.Glow.Color;
            var effects = TextEffects.Pack(style.Outline, style.Glow, font, scale); // per glyph font, w picks its family's settings
            var q = font.GetQuad(glyph, zero, scale);
            var layer = font.LayerOf(glyph); // page in the font texture array

            var quad = data.Slice(idx * 6, 6);
            quad[0] = new VertexUi(q.TopLeft, new Vector2(uv.X0, uv.Y0), color) { ColorChannel2 = outline, ColorChannel3 = glow, Extra = effects, TextureSlot = layer }; //tl
            quad[1] = new VertexUi(q.TopRight, new Vector2(uv.X1, uv.Y0), color) { ColorChannel2 = outline, ColorChannel3 = glow, Extra = effects, TextureSlot = layer }; //tr
            quad[2] = new VertexUi(q.BottomRight, new Vector2(uv.X1, uv.Y1), color) { ColorChannel2 = outline, ColorChannel3 = glow, Extra = effects, TextureSlot = layer }; //br
            quad[3] = quad[0];                                                                                                               //tl
            quad[4] = quad[2];                                                                                                               //br
            quad[5] = new VertexUi(q.BottomLeft, new Vector2(uv.X0, uv.Y1), color) { ColorChannel2 = outline, ColorChannel3 = glow, Extra = effects, TextureSlot = layer }; //bl
            idx++;

            zero.X += Advance(chars, i);
        }

        SetGraphicsBuffer();
    }
}
