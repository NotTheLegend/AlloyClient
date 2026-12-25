using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.UiLib.Core;
using OpenTK.Mathematics;
using OpenTK.Platform;

namespace Alloy.UiLib.Utils;

public static class Extensions {
    extension(MouseButton button) {
        internal MouseButtonFlags AsFlag() => button switch {
            MouseButton.Button1 => MouseButtonFlags.Button1,
            MouseButton.Button2 => MouseButtonFlags.Button2,
            MouseButton.Button3 => MouseButtonFlags.Button3,
            MouseButton.Button4 => MouseButtonFlags.Button4,
            MouseButton.Button5 => MouseButtonFlags.Button5,
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
        };

        internal (EventType<MouseEvent> Down, EventType<MouseEvent> Up, EventType<MouseEvent> Click) AsEventTypes() => button switch {
            MouseButton.Button1 => (MouseEvent.LeftDown, MouseEvent.LeftUp, MouseEvent.LeftClick),
            MouseButton.Button2 => (MouseEvent.RightDown, MouseEvent.RightUp, MouseEvent.RightClick),
            MouseButton.Button3 => (MouseEvent.MiddleDown, MouseEvent.MiddleUp, MouseEvent.MiddleClick),
            MouseButton.Button4 => (MouseEvent.Button4Down, MouseEvent.Button4Up, MouseEvent.Button4Click),
            MouseButton.Button5 => (MouseEvent.Button5Down, MouseEvent.Button5Up, MouseEvent.Button5Click),
            _ => throw new ArgumentOutOfRangeException(nameof(button), button, null)
        };
    }

    extension(Vector2 vector2) {
        internal Vector2i AsInt() => new Vector2i((int)vector2.X, (int)vector2.Y);
    }
}