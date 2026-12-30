using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using OpenTK.Platform;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> Has to be updated every frame, what it scrolls reads the position from it </summary>
public sealed class EditorScrollbar : Container {

    public const int BarWidth = 12;

    private const int CursorSize = 8;
    private const int CursorMargin = 2;
    private const int WheelDistance = 30;

    private readonly NineSliceRect _background = EditorStyle.CreateSlice(EditorStyle.ScrollbarBackground);
    private readonly ObjectRect _cursor = EditorStyle.CreateIcon(EditorStyle.ScrollbarCursor, CursorSize, CursorSize);

    private int _height;
    private int _range;
    private bool _isDragging;

    public int Position { get; private set; } // in pixels, from the top

    private int CursorRange => _height - CursorSize - CursorMargin * 2;

    public EditorScrollbar() {
        MouseChildren = false;
        _cursor.X = CursorMargin;
        AddChild(_background);
        AddChild(_cursor);
        AddEventListener(MouseEvent.LeftDown, () => _isDragging = true);
    }

    /// <param name="height"> Of the bar, what's scrolled should be just as high </param>
    public void Resize(int height, int contentHeight) {
        _height = height;
        _range = Math.Max(0, contentHeight - height);
        _background.Resize(BarWidth, height);
        SetPosition(Position);
    }

    public void SetPosition(int position) {
        Position = Math.Clamp(position, 0, _range);
        _cursor.Y = CursorMargin + (_range == 0 ? 0 : (int)((long)Position * CursorRange / _range));
    }

    public void OnWheel(MouseEvent args) => SetPosition(Position - (int)(args.VerticalDelta * WheelDistance));

    public void Update() {
        _isDragging &= Stage.Mouse.IsButtonDown(MouseButton.Button1);
        if (_isDragging && CursorRange > 0) {
            var cursor = Math.Clamp(GetRelativeMousePosition().Y - CursorMargin - CursorSize / 2, 0, CursorRange);
            SetPosition((int)((long)cursor * _range / CursorRange));
        }
    }
}
