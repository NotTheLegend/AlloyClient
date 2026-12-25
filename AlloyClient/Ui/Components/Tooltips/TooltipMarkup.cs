using System.Globalization;
using Alloy.UiLib.BuiltIn;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> Colored text for <see cref="RichText"/> </summary>
public static class TooltipMarkup {

    public const uint BetterColor = 0x00FF00;
    public const uint WorseColor = 0xFF0000;
    public const uint NeutralColor = 0xFFFF8F;
    public const uint SpecialColor = 0x8A2BE2;
    public const uint WisModColor = 0x4063E3;

    public static string Colored(string text, uint color, bool bold = false) => $"%[color=0x{color:X6}{(bold ? ", style=bold" : "")}]{RichText.Escape(text)}%[reset]";

    public static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    public static string FormatSigned(float value) => value > 0 ? $"+{Format(value)}" : Format(value);
}
