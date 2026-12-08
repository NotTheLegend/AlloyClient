using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Alloy.Common;
using Alloy.UiLib.BuiltIn;
using Microsoft.Extensions.Logging;

namespace Alloy.UiLib.Utils;

internal struct RichStyle(Color color, Color outline) {
    public Color Color = color;
    public Color Outline = outline;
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
/// Keys: color=hex, outline=hex, symbol=name. Flags: reset, stop (everything after is plain text).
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
                if (TryParseColor(value, out var color)) {
                    style.Outline = color;
                } else {
                    Logger.LogWarning("Invalid outline color '{Value}'", value.ToString());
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
