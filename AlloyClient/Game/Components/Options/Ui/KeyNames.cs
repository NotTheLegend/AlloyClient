using System.Runtime.InteropServices;
using OpenTK.Platform;
using OpenTK.Platform.Native.X11;

namespace AlloyClient.Game.Components.Options.Ui;

public static partial class KeyNames {

    // Settings store where a key is, what's printed on it depends on the keyboard layout (Q is A on a french one).
    // OpenTK numbers the keys like USB does, but Windows and Linux still use the numbers of old PC keyboards:
    // Q is 17 in OpenTK and 16 (0x10) for them. A key's place in this string is its PC number
    private const string PcKeys = "  1234567890-=  QWERTYUIOP[]  ASDFGHJKL;'` \\ZXCVBNM,./";
    private const int PcKeyNextToShift = 0x56; // only on european keyboards
    private const int X11KeyOffset = 8;

    private const uint PcKeyToVirtualKey = 1;
    private const uint VirtualKeyToChar = 2;
    private const uint XkbUseCoreKbd = 0x100;

    private const char MaxFontChar = 'ÿ';

    public static string Get(Scancode scancode) => scancode switch {
        Scancode.Unknown => "[Unset]",
        >= Scancode.A and <= Scancode.Z => GetPrinted((char)('A' + (scancode - Scancode.A))),
        >= Scancode.D1 and <= Scancode.D9 => $"{scancode - Scancode.D1 + 1}",
        Scancode.D0 => "0",
        Scancode.Dash => GetPrinted('-'),
        Scancode.Equals => GetPrinted('='),
        Scancode.LeftBrace => GetPrinted('['),
        Scancode.RightBrace => GetPrinted(']'),
        Scancode.Pipe => GetPrinted('\\'),
        Scancode.SemiColon => GetPrinted(';'),
        Scancode.LeftApostrophe => GetPrinted('\''),
        Scancode.GraveAccent => GetPrinted('`'),
        Scancode.Comma => GetPrinted(','),
        Scancode.Period => GetPrinted('.'),
        Scancode.QuestionMark => GetPrinted('/'),
        Scancode.NonUSSlashBar => GetPrinted("< >", PcKeyNextToShift),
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

    private static string GetPrinted(char usName) => GetPrinted($"{usName}", PcKeys.IndexOf(usName));

    private static string GetPrinted(string usName, int pcKey) {
        var symbol = '\0';
        if (OperatingSystem.IsWindows()) {
            symbol = GetWindowsSymbol(pcKey);
        } else if (OperatingSystem.IsLinux()) {
            symbol = GetLinuxSymbol(pcKey);
        }

        symbol = char.ToUpperInvariant(symbol);
        return symbol is > ' ' and <= MaxFontChar ? $"{symbol}" : usName;
    }

    private static char GetWindowsSymbol(int pcKey) => (char)MapVirtualKeyW(MapVirtualKeyW((uint)pcKey, PcKeyToVirtualKey), VirtualKeyToChar);

    private static char GetLinuxSymbol(int pcKey) {
        if (Toolkit.Window is not X11WindowComponent window) {
            return '\0';
        }

        var display = window.GetX11Display();
        XkbGetState(display, XkbUseCoreKbd, out var state);
        var keySym = XkbKeycodeToKeysym(display, (byte)(pcKey + X11KeyOffset), state.Layout, 0);
        return (uint)keySym switch {
            <= MaxFontChar => (char)keySym, // the first ones are the same as the characters
            0xFE50 => '`', // these are accents that wait for a letter
            0xFE51 => '´',
            0xFE52 => '^',
            0xFE53 => '~',
            0xFE57 => '¨',
            _ => '\0'
        };
    }

    [LibraryImport("user32")]
    private static partial uint MapVirtualKeyW(uint code, uint mapType);

    [LibraryImport("libX11.so.6")]
    private static partial int XkbGetState(nint display, uint device, out XkbState state);

    [LibraryImport("libX11.so.6")]
    private static partial nuint XkbKeycodeToKeysym(nint display, byte keycode, uint layout, uint level);

    [StructLayout(LayoutKind.Sequential, Size = 18)]
    private struct XkbState {
        public byte Layout;
    }
}
