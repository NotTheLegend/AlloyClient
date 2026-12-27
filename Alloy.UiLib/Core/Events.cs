using System;
using System.Collections.Generic;
using OpenTK.Mathematics;
using OpenTK.Platform;

namespace Alloy.UiLib.Core;

public enum EventPhase {
    Capture,
    Target,
    Bubble
}

[Flags]
public enum EventMod {
    None = 1 << 0,
    Bubble = 1 << 1,
}

public record struct EventType<T>(string Id) where T : Event {
    public static implicit operator EventType<T>(string id) => string.IsNullOrWhiteSpace(id) ? throw new Exception() : new EventType<T>(id);
    public static implicit operator string(EventType<T> type) => type.Id;
}

public class Event(EventType<Event> type, EventMod mods = EventMod.None) {
    
    public readonly string Type = type.Id;
    
    public readonly EventMod Mods = mods;
    
    public bool Bubbles => (Mods & EventMod.Bubble) != 0;

    public object Target { get; private set; }
    
    public object CurrentTarget { get; private set; }
    
    public EventPhase Phase { get; internal set; }

    internal bool Stop;
    
    internal bool ImmediateStop;

    internal void SetTarget(object target) => Target = target;
    internal void SetCurrentTarget(object target) => CurrentTarget = target;

    public void StopPropagation() => Stop = true;
    
    public void StopImmediatePropagation() => ImmediateStop = Stop = true;
    
    public bool IsDefaultPrevented { get; private set; }
    
    /// <summary>
    /// Only KeyDown, ButtonDown and FocusMove have a default: moving, pressing or closing something with the focus.
    /// Other listeners still get the event, and typing in a <see cref="BuiltIn.TextInput"/> still works
    /// </summary>
    public void PreventDefault() => IsDefaultPrevented = true;
    
    public static readonly EventType<Event> AddedToStage = "addedToStage";
    public static readonly EventType<Event> RemovedFromStage = "removedFromStage";
    public static readonly EventType<Event> Added = "added";
    public static readonly EventType<Event> Removed = "removed";
    public static readonly EventType<Event> EnterFrame = "enterFrame";
    public static readonly EventType<Event> Changed = "changed";
    public static readonly EventType<Event> Activate = "activate";
    public static readonly EventType<Event> Deactivate = "deactivate";
    public static readonly EventType<Event> Cancel = "cancel"; // for the open modal, or the stage if there's none
}

/// <summary>
/// Keyboard events are *ONLY* dispatched on stage layer, if listeners are put on any other sprite they will not trigger!
/// </summary>
public class KeyboardEvent(EventType<KeyboardEvent> type, Key key, Scancode code, bool ctrl, bool shift, bool alt) : Event(type.Id, EventMod.Bubble) {
    public readonly Key Key = key;
    public readonly Scancode Code = code;
    public readonly bool Ctrl = ctrl;
    public readonly bool Shift = shift;
    public readonly bool Alt = alt;
    
    public static readonly EventType<KeyboardEvent> KeyDown = "keyDown";
    public static readonly EventType<KeyboardEvent> KeyUp = "keyUp";
}

/// <summary>
/// Controller events are *ONLY* dispatched on stage layer, if listeners are put on any other sprite they will not trigger!
/// </summary>
public class ControllerEvent(EventType<ControllerEvent> type, ControllerButton button = default) : Event(type.Id, EventMod.Bubble) {
    public readonly ControllerButton Button = button; // only for down and up

    public static readonly EventType<ControllerEvent> ButtonDown = "controllerButtonDown";
    public static readonly EventType<ControllerEvent> ButtonUp = "controllerButtonUp";
    public static readonly EventType<ControllerEvent> DeviceChanged = "controllerDeviceChanged";
}

public class MouseEvent(EventType<MouseEvent> type, Vector2i coords = new (), Vector2 delta = new (), bool shiftKey = false, bool ctrlKey = false, bool altKey = false, MouseButton button = MouseButton.Button1) : Event(type.Id, EventMod.Bubble) {
    public readonly Vector2i Coords = coords;
    public readonly float VerticalDelta = delta.Y;
    public readonly float HorizontalDelta = delta.X;
    public readonly bool ShiftKey = shiftKey;
    public readonly bool CtrlKey = ctrlKey;
    public readonly bool AltKey = altKey;
    public readonly MouseButton Button = button; // only for down, up and click

    public static readonly EventType<MouseEvent> LeftClick = "leftClick";
    public static readonly EventType<MouseEvent> MiddleClick = "middleClick";
    public static readonly EventType<MouseEvent> RightClick = "rightClick";
    public static readonly EventType<MouseEvent> Button4Click = "button4Click";
    public static readonly EventType<MouseEvent> Button5Click = "button5Click";
    public static readonly EventType<MouseEvent> MouseOver = "mouseOver";
    public static readonly EventType<MouseEvent> MouseOut = "mouseOut";
    public static readonly EventType<MouseEvent> LeftDown = "leftDown";
    public static readonly EventType<MouseEvent> MiddleDown = "middleDown";
    public static readonly EventType<MouseEvent> RightDown = "rightDown";
    public static readonly EventType<MouseEvent> Button4Down = "button4Down";
    public static readonly EventType<MouseEvent> Button5Down = "button5Down";
    public static readonly EventType<MouseEvent> LeftUp = "leftUp";
    public static readonly EventType<MouseEvent> MiddleUp = "middleUp";
    public static readonly EventType<MouseEvent> RightUp = "rightUp";
    public static readonly EventType<MouseEvent> Button4Up = "button4Up";
    public static readonly EventType<MouseEvent> Button5Up = "button5Up";
    public static readonly EventType<MouseEvent> MouseMove = "mouseMove";
    public static readonly EventType<MouseEvent> ScrollVertical = "scrollVertical";
    public static readonly EventType<MouseEvent> ScrollHorizontal = "scrollHorizontal";

    private static readonly HashSet<EventType<MouseEvent>> ButtonTypes = [
        LeftClick, MiddleClick, RightClick, Button4Click, Button5Click,
        LeftDown, MiddleDown, RightDown, Button4Down, Button5Down,
        LeftUp, MiddleUp, RightUp, Button4Up, Button5Up,
        ScrollVertical, ScrollHorizontal
    ];
    
    internal static bool IsButtonType(EventType<MouseEvent> type) => ButtonTypes.Contains(type);
}

public class FocusEvent(EventType<FocusEvent> type, FocusDirection direction = FocusDirection.Next) : Event(type.Id, EventMod.Bubble) {
    public readonly FocusDirection Direction = direction; // only for FocusMove

    public static readonly EventType<FocusEvent> FocusIn = "focusIn";
    public static readonly EventType<FocusEvent> FocusOut = "focusOut";
    public static readonly EventType<FocusEvent> FocusMove = "focusMove";
}

/// <summary>
/// Resize events are *ONLY* dispatched on stage layer, if listeners are put on any other sprite they will not trigger!
/// </summary>
public class ResizeEvent(int width, int height) : Event(Resize.Id) {
    public readonly int Width = width;
    public readonly int Height = height;
    
    public static readonly EventType<ResizeEvent> Resize = "resize";
}