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
    TitleBackground = 6,
    TitleGraphic = 7,
    Minimap = 8,
    Ellipse = 9,
    Vector = 10, // Graphics fills: fill/outline/glow bands from the distance to the edge in Uv.x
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

/// <summary>
/// Font variant. Italics load from the font family when it has them (matched by name),
/// otherwise the upright weight is slanted (<see cref="Data.BitmapFont.Slant"/>)
/// </summary>
public enum FontType : int {
    Normal = 0,
    Bold = 1,
    Bolder = 2,
    Italic = 3,
    BoldItalic = 4,
    BolderItalic = 5
}

public enum TaskState {
    Completed,
    Faulted,
    Canceled
}