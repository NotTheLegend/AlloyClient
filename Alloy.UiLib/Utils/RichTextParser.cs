// <claude-generated/>

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alloy.Common;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using Microsoft.Extensions.Logging;

namespace Alloy.UiLib.Utils;

/// <summary>Per character style, outline/glow sizes in local px like <see cref="TextEffects"/></summary>
internal struct RichStyle(Color color, in TextEffects effects) {
    public Color Color = color;
    /// <summary>Font size in local px, 0 = the text's own font size</summary>
    public float Size = 0f;
    /// <summary>Font variant as a <see cref="FontType"/>, -1 = the text's own font</summary>
    public int Font = -1;
    /// <summary>Font family from <c>font=</c>, null = the text's own family</summary>
    public FontFamily Family = null;
    public OutlineStyle Outline = effects.Outline;
    public GlowStyle Glow = effects.Glow;
}

internal struct RichChar(char c, in RichStyle style, int symbol = -1) {
    /// <summary>Object replacement character, used as the char of a symbol slot</summary>
    public const char SymbolChar = '￼';

    public readonly char Char = c;
    public readonly RichStyle Style = style;
    /// <summary>Index into the parsed symbol list, -1 when this is a glyph</summary>
    public readonly int Symbol = symbol;
    /// <summary>Set by layout, a wrapped line starts at this char</summary>
    public bool BreakBefore;

    public bool IsSymbol => Symbol >= 0;
}

/// <summary>
/// Markup: <c>%[key=value, flag]</c> tags, <c>%%</c> for a literal %.
/// Keys: color=hex, size=px, font=registered family name, style=normal|bold|italic|bolditalic, outline=hex [size [align]], glow=hex [size], outlineSize=px, outlineAlign=inner|center|outer,
/// glowSize=px, symbol=name. Flags: reset, stop (everything after is plain text).
/// </summary>
internal static class RichTextParser {

    private static readonly ILogger Logger = UiRender.LogFactory.CreateLogger("RichTextParser");

    private const int MaxSymbolNameLength = 32;

    public static void Parse(string markup, in RichStyle defaults, List<RichChar> output, List<string> symbols) {
        output.Clear();
        symbols.Clear();

        var style = defaults;
        var raw = false;
        var len = markup.Length;

        for (var i = 0; i < len; i++) {
            var c = markup[i];

            if (!raw && c == '%' && i + 1 < len) {
                var next = markup[i + 1];
                if (next == '%') {
                    output.Add(new RichChar('%', style));
                    i++;
                    continue;
                }

                if (next == '[') {
                    var close = markup.IndexOf(']', i + 2);
                    if (close >= 0) {
                        ParseTag(markup.AsSpan(i + 2, close - i - 2), defaults, ref style, ref raw, output, symbols);
                        i = close;
                        continue;
                    }
                }
            }

            output.Add(new RichChar(c, style));
        }
    }

    private static void ParseTag(ReadOnlySpan<char> tag, in RichStyle defaults, ref RichStyle style, ref bool raw, List<RichChar> output, List<string> symbols) {
        while (!tag.IsEmpty) {
            var comma = tag.IndexOf(',');
            var part = (comma < 0 ? tag : tag[..comma]).Trim();
            tag = comma < 0 ? ReadOnlySpan<char>.Empty : tag[(comma + 1)..];

            if (part.IsEmpty) {
                continue;
            }

            var eq = part.IndexOf('=');
            var key = (eq < 0 ? part : part[..eq]).Trim();
            var value = eq < 0 ? ReadOnlySpan<char>.Empty : part[(eq + 1)..].Trim();

            if (key.Equals("reset", StringComparison.OrdinalIgnoreCase)) {
                style = defaults;
            } else if (key.Equals("stop", StringComparison.OrdinalIgnoreCase)) {
                raw = true;
            } else if (key.Equals("color", StringComparison.OrdinalIgnoreCase)) {
                if (TryParseColor(value, out var color)) {
                    style.Color = color;
                } else {
                    Logger.LogWarning("Invalid color '{Value}'", value.ToString());
                }
            } else if (key.Equals("outline", StringComparison.OrdinalIgnoreCase)) {
                if (!TryParseOutline(value, ref style)) {
                    Logger.LogWarning("Invalid outline '{Value}', use color [size [inner|center|outer]]", value.ToString());
                }
            } else if (key.Equals("glow", StringComparison.OrdinalIgnoreCase)) {
                if (!TryParseGlow(value, ref style)) {
                    Logger.LogWarning("Invalid glow '{Value}', use color [size]", value.ToString());
                }
            } else if (key.Equals("size", StringComparison.OrdinalIgnoreCase)) {
                if (TryParseSize(value, out var size) && size > 0f) {
                    style.Size = size;
                } else {
                    Logger.LogWarning("Invalid font size '{Value}'", value.ToString());
                }
            } else if (key.Equals("font", StringComparison.OrdinalIgnoreCase)) {
                if (FontCollection.TryGet(value.ToString(), out var family)) {
                    style.Family = family;
                } else {
                    Logger.LogWarning("Unknown font '{Value}', fonts are registered with UiRender.RegisterFont", value.ToString());
                }
            } else if (key.Equals("style", StringComparison.OrdinalIgnoreCase)) {
                if (Enum.TryParse<FontType>(value, true, out var font) && Enum.IsDefined(font)) {
                    style.Font = (int)font;
                } else {
                    Logger.LogWarning("Invalid font style '{Value}', use normal, bold, bolder, italic, bolditalic or bolderitalic", value.ToString());
                }
            } else if (key.Equals("outlineSize", StringComparison.OrdinalIgnoreCase)) {
                if (TryParseSize(value, out var size)) {
                    style.Outline = style.Outline with { Size = size };
                } else {
                    Logger.LogWarning("Invalid outline size '{Value}'", value.ToString());
                }
            } else if (key.Equals("outlineAlign", StringComparison.OrdinalIgnoreCase)) {
                if (TryParseAlign(value, out var align)) {
                    style.Outline = style.Outline with { Align = align };
                } else {
                    Logger.LogWarning("Invalid outline align '{Value}', use inner, center or outer", value.ToString());
                }
            } else if (key.Equals("glowSize", StringComparison.OrdinalIgnoreCase)) {
                if (TryParseSize(value, out var size)) {
                    style.Glow = style.Glow with { Size = size };
                } else {
                    Logger.LogWarning("Invalid glow size '{Value}'", value.ToString());
                }
            } else if (key.Equals("symbol", StringComparison.OrdinalIgnoreCase)) {
                var name = value.ToString();
                if (RichText.HasSymbol(name)) {
                    output.Add(new RichChar(RichChar.SymbolChar, style, symbols.Count));
                    symbols.Add(name);
                } else {
                    Logger.LogWarning("Unknown symbol '{Name}'", name);
                }
            } else {
                Logger.LogWarning("Unknown rich text key '{Key}'", key.ToString());
            }
        }
    }

    /// <summary><c>color [size [align]]</c>, space separated (<see cref="OutlineStyle.ToString"/>), only applied when all of it is valid</summary>
    private static bool TryParseOutline(ReadOnlySpan<char> value, ref RichStyle style) {
        var color = NextToken(ref value);
        var size = NextToken(ref value);
        var alignText = NextToken(ref value);
        if (!value.IsEmpty || !TryParseColor(color, out var parsedColor)) {
            return false;
        }

        var parsedSize = style.Outline.Size;
        if (!size.IsEmpty && !TryParseSize(size, out parsedSize)) {
            return false;
        }

        var align = style.Outline.Align;
        if (!alignText.IsEmpty && !TryParseAlign(alignText, out align)) {
            return false;
        }

        style.Outline = new OutlineStyle(parsedColor, parsedSize, align);
        return true;
    }

    /// <summary><c>color [size]</c>, space separated (<see cref="GlowStyle.ToString"/>), only applied when all of it is valid</summary>
    private static bool TryParseGlow(ReadOnlySpan<char> value, ref RichStyle style) {
        var color = NextToken(ref value);
        var size = NextToken(ref value);
        if (!value.IsEmpty || !TryParseColor(color, out var parsedColor)) {
            return false;
        }

        var parsedSize = style.Glow.Size;
        if (!size.IsEmpty && !TryParseSize(size, out parsedSize)) {
            return false;
        }

        style.Glow = new GlowStyle(parsedColor, parsedSize);
        return true;
    }

    private static ReadOnlySpan<char> NextToken(ref ReadOnlySpan<char> value) {
        value = value.TrimStart();
        var space = value.IndexOfAny(' ', '\t');
        var token = space < 0 ? value : value[..space];
        value = space < 0 ? ReadOnlySpan<char>.Empty : value[space..].TrimStart();
        return token;
    }

    private static bool TryParseAlign(ReadOnlySpan<char> value, out OutlineAlign align) =>
        Enum.TryParse(value, true, out align) && Enum.IsDefined(align);

    /// <summary><c>0xRRGGBB</c>, or <c>0xAARRGGBB</c> when not opaque, the forms <see cref="TryParseColor"/> reads</summary>
    internal static string FormatColor(Color color) {
        var rgb = ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        return color.A == 255 ? $"0x{rgb:X6}" : $"0x{((uint)color.A << 24) | rgb:X8}";
    }

    private static bool TryParseSize(ReadOnlySpan<char> value, out float size) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out size) && float.IsFinite(size) && size >= 0f;

    private static bool TryParseColor(ReadOnlySpan<char> value, out Color color) {
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) {
            value = value[2..];
        } else if (value.StartsWith("#")) {
            value = value[1..];
        }

        if (value.Length == 6 && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb)) {
            color = Color.RGB(rgb);
            return true;
        }

        if (value.Length == 8 && uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var argb)) { // AARRGGBB
            color = new Color(Color.RGB(argb & 0xFFFFFF), (int)(argb >> 24)); // exact byte, so FormatColor round-trips
            return true;
        }

        color = default;
        return false;
    }

    public static bool IsValidSymbolName(ReadOnlySpan<char> name) {
        if (name.IsEmpty || name.Length > MaxSymbolNameLength) {
            return false;
        }

        foreach (var c in name) {
            if (!IsSymbolNameChar(c)) {
                return false;
            }
        }

        return true;
    }

    private static bool IsSymbolNameChar(char c) => char.IsAsciiLetterOrDigit(c) || c == '_';

    public static string Escape(string input, HashSet<string> allowedSymbols) {
        if (string.IsNullOrEmpty(input)) {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length + 8);
        var len = input.Length;
        var allowSymbols = allowedSymbols is { Count: > 0 };

        for (var i = 0; i < len; i++) {
            var c = input[i];

            if (c == '%') {
                sb.Append("%%");
                continue;
            }

            if (allowSymbols && c == ':' && TryReadShortcode(input, i, allowedSymbols, out var name)) {
                sb.Append("%[symbol=").Append(name).Append(']');
                i += name.Length + 1; // skip name and closing ':'
                continue;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    /// <summary>Reads <c>:name:</c> starting at the colon at <paramref name="start"/>, only allowed and registered symbols match</summary>
    private static bool TryReadShortcode(string input, int start, HashSet<string> allowed, out string name) {
        name = null;

        var end = start + 1;
        var limit = Math.Min(input.Length, start + 2 + MaxSymbolNameLength);
        while (end < limit && IsSymbolNameChar(input[end])) {
            end++;
        }

        if (end == start + 1 || end >= input.Length || input[end] != ':') {
            return false;
        }

        var span = input.AsSpan(start + 1, end - start - 1);
        string candidate;
        if (allowed.TryGetAlternateLookup<ReadOnlySpan<char>>(out var lookup)) {
            if (!lookup.TryGetValue(span, out candidate)) { // no allocation for non matches
                return false;
            }
        } else {
            candidate = span.ToString();
            if (!allowed.Contains(candidate)) {
                return false;
            }
        }

        if (!RichText.HasSymbol(candidate)) {
            return false;
        }

        name = candidate;
        return true;
    }
}
