using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.MapEditor.Tools;
using OpenTK.Platform;

namespace AlloyClient.Ui.MapEditor;

/// <summary> The whole area behind the panels. Moves the camera and tells the tools which tiles are clicked, the map itself is drawn by the renderer </summary>
public sealed class MapViewport : UiElement {

    private const float TurnTime = 150; // ms for each step

    private readonly Editor _editor;
    private readonly ColorRect _hitbox = new(new ColorRectConfig { Alpha = 0 });

    private Vector2i _screen = Vector2i.One;
    private bool _isMouseOver;

    private bool _isPanning;
    private Vector2i _panStart; // where the mouse was the last time

    private Tool _pressed; // the tool can't change until it's released
    private Vector2i _pressedTile; // the last one it was on
    private bool _isDragged;

    public int Zoom => _editor.Map?.Zoom ?? EditorCamera.DefaultZoom;

    public EditorCamera Camera => new(_editor.Map?.ViewCenter ?? Vector2.Zero, Zoom, _editor.Map?.Angle ?? 0, _screen);

    public MapViewport(Editor editor) {
        _editor = editor;
        AddChild(_hitbox);

        AddEventListener(MouseEvent.MouseOver, () => _isMouseOver = true);
        AddEventListener(MouseEvent.MouseOut, () => _isMouseOver = false);
        AddEventListener(MouseEvent.LeftDown, OnLeftDown);
        AddEventListener(MouseEvent.MiddleDown, OnMiddleDown);
        AddEventListener(MouseEvent.ScrollVertical, OnWheel);
    }

    protected override void OnResize(ResizeEvent args) {
        _screen = new Vector2i(Math.Max(1, args.Width), Math.Max(1, args.Height));
        _hitbox.Resize(_screen.X, _screen.Y);
    }

    #region Camera

    public void SetZoom(int zoom) {
        if (_editor.Map != null) {
            _editor.Map.Zoom = Math.Clamp(zoom, EditorCamera.MinZoom, EditorCamera.MaxZoom);
        }
    }

    /// <param name="steps"> To the right, negative for left. Same directions as in the game </param>
    public void Rotate(int steps) {
        if (_editor.Map != null && !IsPressed) {
            _editor.Map.Turns += steps;
        }
    }

    private void UpdateRotation() {
        if (_editor.Map is not { } map) {
            return;
        }

        var distance = map.Turns * EditorCamera.TurnAngle - map.Angle;
        var step = (float)Stage.GameTime.ElapsedMs / TurnTime * EditorCamera.TurnAngle;
        if (MathF.Abs(distance) > step) {
            map.Angle += MathF.Sign(distance) * step;
        } else {
            map.Turns %= EditorCamera.FullTurn;
            map.Angle = map.Turns * EditorCamera.TurnAngle;
        }
    }

    /// <summary> What's in the center always stays on the map, otherwise it's easy to get lost </summary>
    private void MoveTo(Vector2 center) => _editor.Map.ViewCenter = Vector2.Clamp(center, Vector2.Zero, new Vector2(_editor.Map.Width, _editor.Map.Height));

    private void OnMiddleDown(MouseEvent args) {
        _isPanning = _editor.Map != null;
        _panStart = args.Coords;
    }

    private void UpdatePan() {
        if (!_isPanning || _editor.Map == null) {
            return;
        }

        var mouse = Stage.Mouse.GetMousePosition();
        MoveTo(Camera.Center - Camera.TurnToMap((Vector2)(mouse - _panStart)) / Camera.TileSize);
        _panStart = mouse;
        _isPanning = Stage.Mouse.IsButtonDown(MouseButton.Button3);
    }

    private void OnWheel(MouseEvent args) {
        if (_editor.Map == null || args.VerticalDelta == 0) {
            return;
        }

        var direction = Math.Sign(args.VerticalDelta);
        if (args.CtrlKey) {
            if (_editor.Tool.HasSize) {
                _editor.Brush.SetSize(_editor.Brush.Size + direction);
            }

            return;
        }

        // The same tile stays under the mouse
        var before = Camera.ScreenToMap(args.Coords);
        SetZoom(GetNextZoom(Zoom, direction));
        MoveTo(Camera.Center + before - Camera.ScreenToMap(args.Coords));
    }

    /// <summary> A third more or less, at least 1 </summary>
    private static int GetNextZoom(int zoom, int direction) => direction > 0 ? zoom + zoom / 3 + 1 : Math.Min(zoom - 1, (int)MathF.Round(zoom / 4f * 3));

    #endregion

    #region Tools

    private void OnLeftDown(MouseEvent args) {
        if (_editor.Map == null || _pressed != null) {
            return;
        }

        var tile = Camera.ScreenToTile(args.Coords);
        if (!_editor.Map.Contains(tile)) {
            return;
        }

        _pressed = args.ShiftKey ? _editor.GetTool(ToolId.Select) : _editor.Tool; // holding shift always selects
        _pressedTile = tile;
        _isDragged = false;
        _editor.IsCtrlDown = args.CtrlKey;
        _pressed.Press(tile);
    }

    private void UpdateTool() {
        var map = _editor.Map;
        var tile = Camera.ScreenToTile(Stage.Mouse.GetMousePosition());
        _editor.HoveredTile = map != null && _isMouseOver && map.Contains(tile) ? tile : null;

        if (_pressed == null) {
            return;
        }

        _editor.IsCtrlDown = Stage.Keyboard.IsCtrlDown();
        if (tile != _pressedTile) {
            _isDragged = true;
            DragTo(tile);
        }

        if (Stage.Mouse.IsButtonUp(MouseButton.Button1)) {
            Release();
        }
    }

    /// <summary> The mouse can move many tiles in a single frame, strokes would have gaps without the ones between them </summary>
    private void DragTo(Vector2i tile) {
        if (!_pressed.NeedsEveryTile) {
            _pressedTile = tile;
            _pressed.Drag(tile);
            return;
        }

        var start = _pressedTile;
        var steps = Math.Max(Math.Abs(tile.X - start.X), Math.Abs(tile.Y - start.Y));
        for (var i = 1; i <= steps; i++) {
            _pressedTile = start + new Vector2i((int)MathF.Round((float)(tile.X - start.X) * i / steps), (int)MathF.Round((float)(tile.Y - start.Y) * i / steps));
            _pressed.Drag(_pressedTile);
        }
    }

    /// <summary> Has to be called before anything else changes the map, the tool isn't done with it yet </summary>
    public void Release() {
        var tool = _pressed;
        _pressed = null;
        tool?.Release(_pressedTile, _isDragged);
    }

    public bool IsPressed => _pressed != null;

    #endregion

    public void Update() {
        UpdateRotation();
        UpdatePan();
        UpdateTool();
    }
}
