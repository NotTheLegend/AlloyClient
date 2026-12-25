using System.Runtime.InteropServices;
using OpenTK.Platform;

namespace AlloyClient.Game.Components.Options.Ui;

public static partial class KeyNames {

    private const uint VirtualKeyToChar = 2;
    private const char MaxFontChar = 'ÿ';

    public static string Get(Scancode scancode) => scancode switch {
        Scancode.Unknown => "[Unset]",
        (>= Scancode.A and <= Scancode.D0) or (>= Scancode.Dash and <= Scancode.QuestionMark) or Scancode.NonUSSlashBar => GetPrinted(scancode),
        Scancode.Return => "Enter",
        Scancode.Escape => "Esc",
        Scancode.Spacebar => "Space",
        Scancode.PrintScreen => "PrtScrn",
        Scancode.ScrollLock => "ScrLock",
        Scancode.PageUp => "PgUp",
        Scancode.PageDown => "PgDn",
        Scancode.RightArrow => "Right",
        Scancode.LeftArrow => "Left",
        Scancode.DownArrow => "Down",
        Scancode.UpArrow => "Up",
        >= Scancode.Keypad1 and <= Scancode.Keypad9 => $"Numpad {scancode - Scancode.Keypad1 + 1}",
        Scancode.Keypad0 => "Numpad 0",
        Scancode.KeypadEnter => "Numpad Enter",
        Scancode.KeypadForwardSlash => "Numpad /",
        Scancode.KeypadPeriod => "Numpad .",
        Scancode.KeypadStar => "Numpad *",
        Scancode.KeypadDash => "Numpad -",
        Scancode.KeypadPlus => "Numpad +",
        Scancode.KeypadEquals => "Numpad =",
        Scancode.KeypadComma => "Numpad ,",
        Scancode.Application => "Menu",
        Scancode.LeftControl => "Ctrl",
        Scancode.LeftShift => "Shift",
        Scancode.LeftAlt => "Alt",
        Scancode.LeftGUI => "Win",
        Scancode.RightControl => "R Ctrl",
        Scancode.RightShift => "R Shift",
        Scancode.RightAlt => "R Alt",
        Scancode.RightGUI => "R Win",
        Scancode.PlayPause => "Play",
        Scancode.VolumeIncrement => "Vol Up",
        Scancode.VolumeDecrement => "Vol Down",
        _ => $"{scancode}"
    };

    // A scancode is only a place on the keyboard, what's printed there depends on the layout (Q is A on a french one)
    private static string GetPrinted(Scancode scancode) {
        var key = Toolkit.Keyboard.GetKeyFromScancode(scancode);
        return key switch {
            (>= Key.D0 and <= Key.D9) or (>= Key.A and <= Key.Z) => $"{(char)key}",
            Key.Plus => GetSymbol(0xBB, "="),
            Key.Comma => GetSymbol(0xBC, ","),
            Key.Minus => GetSymbol(0xBD, "-"),
            Key.Period => GetSymbol(0xBE, "."),
            Key.OEM1 => GetSymbol(0xBA, ";"),
            Key.OEM2 => GetSymbol(0xBF, "/"),
            Key.OEM3 => GetSymbol(0xC0, "`"),
            Key.OEM4 => GetSymbol(0xDB, "["),
            Key.OEM5 => GetSymbol(0xDC, "\\"),
            Key.OEM6 => GetSymbol(0xDD, "]"),
            Key.OEM7 => GetSymbol(0xDE, "'"),
            Key.OEM8 => GetSymbol(0xDF, "OEM8"),
            Key.OEM102 => GetSymbol(0xE2, "< >"),
            _ => $"{scancode}"
        };
    }

    private static string GetSymbol(uint virtualKey, string usName) {
        if (!OperatingSystem.IsWindows()) {
            return usName;
        }

        var symbol = char.ToUpper((char)MapVirtualKeyW(virtualKey, VirtualKeyToChar));
        return symbol is > ' ' and <= MaxFontChar ? $"{symbol}" : usName;
    }

    [LibraryImport("user32")]
    private static partial uint MapVirtualKeyW(uint code, uint mapType);
}
