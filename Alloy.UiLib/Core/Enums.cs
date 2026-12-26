using System;

namespace Alloy.UiLib.Core;

public readonly record struct UiAnchor { // enums dont extend IEquatable, hence this hack

    internal readonly byte Value;

    private UiAnchor(byte value) {
        Value = value;
    }

    public static implicit operator UiAnchor(byte type) => new(type);

    public static implicit operator byte(UiAnchor anchor) => anchor.Value;

    public static readonly UiAnchor None = 0;
    public static readonly UiAnchor TopLeft = 1;
    public static readonly UiAnchor TopMiddle = 2;
    public static readonly UiAnchor TopRight = 3;
    public static readonly UiAnchor MiddleLeft = 4;
    public static readonly UiAnchor Middle = 5;
    public static readonly UiAnchor MiddleRight = 6;
    public static readonly UiAnchor BottomLeft = 7;
    public static readonly UiAnchor BottomMiddle = 8;
    public static readonly UiAnchor BottomRight = 9;
}

public enum TextureType : byte {
    None = 255,
    SolidColor = 0,
    GameAtlas = 1,
    UiAtlas = 2,
    UiAtlasLinear = 3,
    UiSlice = 4,
    Text = 5,
    Minimap = 6,
    Ellipse = 7,
    Vector = 8
}

public enum CollisionType : byte {
    Square,
    Ellipse,
    Vertices,
    Custom
}

[Flags]
public enum CutEdges : uint {
    None = 0,
    TopLeft = 1 << 1,
    TopRight = 1 << 2,
    BottomRight = 1 << 3,
    BottomLeft = 1 << 4,
    Left = TopLeft | BottomLeft,
    Right = TopRight | BottomRight,
    Top = TopLeft | TopRight,
    Bottom = BottomLeft | BottomRight,
    All = Top | Bottom
}

public enum FontType : int {
    Normal = 0,
    Bold = 1,
    Italic = 2,
    BoldItalic = 3,
}

public enum FocusDirection {
    Next,
    Previous,
    Up,
    Down,
    Left,
    Right
}

public enum ControllerType {
    None,
    Xbox, // also the ones that aren't known
    PlayStation,
    Switch
}

/// <summary>
/// By their place on the controller, the bottom one is A on Xbox, Cross on PlayStation and B on Switch
/// </summary>
public enum ControllerButton {
    // Up to the touchpad these have the same numbers as SDL's
    South,
    East,
    West,
    North,
    Select,
    Guide, // the system uses this one itself
    Start,
    LeftStick,
    RightStick,
    LeftShoulder,
    RightShoulder,
    DPadUp,
    DPadDown,
    DPadLeft,
    DPadRight,
    Share,
    RightPaddle1,
    LeftPaddle1,
    RightPaddle2,
    LeftPaddle2,
    Touchpad,
    LeftTrigger,
    RightTrigger,
    LeftStickUp,
    LeftStickDown,
    LeftStickLeft,
    LeftStickRight,
    RightStickUp,
    RightStickDown,
    RightStickLeft,
    RightStickRight
}

public enum TaskState {
    Completed,
    Faulted,
    Canceled
}