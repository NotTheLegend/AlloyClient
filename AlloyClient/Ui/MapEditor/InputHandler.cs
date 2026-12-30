using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.MapEditor.Panels;
using AlloyClient.Ui.MapEditor.Tools;
using OpenTK.Platform;

namespace AlloyClient.Ui.MapEditor;

/// <summary> Every key of the editor </summary>
public sealed class InputHandler(Editor editor, MapViewport viewport, ElementsPanel elements, HotkeysPanel hotkeys, DebugPanel debug) {

    private const double RepeatDelay = 500; // ms until undo and redo are repeated while they're held
    private const double RepeatInterval = 60;

    private const double RotateTime = 400; // ms, longer than this is for something else

    private Scancode? _rotateKey; // nothing else was used since it was pressed
    private double _rotateStart;

    private Action _repeated;
    private Scancode _repeatedKey;
    private double _nextRepeat;

    public void OnKeyDown(Stage stage, KeyboardEvent args) {
        CancelRotation();
        if (stage.Focus is TextInput input) {
            if (args.Key is Key.Return or Key.KeypadEnter or Key.Escape) {
                input.UnFocus();
            }

            return;
        }

        if (viewport.IsPressed) { // the tool isn't done yet
            return;
        }

        if (IsRotateKey(args.Code)) {
            if (!args.Shift && !(args.Ctrl && args.Alt)) {
                _rotateKey = args.Code;
                _rotateStart = Stage.GameTime.TotalMs;
            }

            return;
        }

        if (args.Ctrl) {
            OnCtrlKey(args);
            return;
        }

        if (args.Shift && OnShiftKey(args.Key)) {
            return;
        }

        switch (args.Key) {
            case Key.M:
                editor.SetTool(ToolId.Select);
                break;
            case Key.B:
                editor.SetTool(ToolId.Pencil);
                break;
            case Key.E:
                editor.SetTool(ToolId.Eraser);
                break;
            case Key.I:
                editor.SetTool(ToolId.Picker);
                break;
            case Key.G:
                editor.SetTool(ToolId.Bucket);
                break;
            case Key.L:
                editor.SetTool(ToolId.Line);
                break;
            case Key.U:
                editor.SetTool(ToolId.Shape);
                break;
            case Key.D:
                editor.SetTool(ToolId.Edit);
                break;
            case Key.T:
                editor.Brush.DrawType = (DrawType)(((int)editor.Brush.DrawType + 1) % 3);
                break;
            case Key.Q:
                editor.QualityTiles = !editor.QualityTiles;
                break;
            case Key.F3:
                debug.Visible = !debug.Visible;
                break;
            case Key.Escape:
                editor.ClearSelection();
                break;
            case Key.Delete:
                editor.EraseSelection();
                break;
            case Key.LeftArrow:
                MoveSelection(-1, 0);
                break;
            case Key.RightArrow:
                MoveSelection(1, 0);
                break;
            case Key.UpArrow:
                MoveSelection(0, -1);
                break;
            case Key.DownArrow:
                MoveSelection(0, 1);
                break;
            case >= Key.D0 and <= Key.D9:
                OnNumber(args.Key - Key.D0);
                break;
        }
    }

    private static bool IsRotateKey(Scancode key) => key is Scancode.LeftControl or Scancode.RightControl or Scancode.LeftAlt or Scancode.RightAlt;

    /// <summary> Ctrl and Alt are also held for other things, so they only rotate when they're pressed and released by themselves </summary>
    public void OnKeyUp(KeyboardEvent args) {
        if (_rotateKey == args.Code && Stage.GameTime.TotalMs - _rotateStart < RotateTime) {
            viewport.Rotate(args.Code is Scancode.LeftControl or Scancode.RightControl ? -1 : 1);
        }

        CancelRotation();
    }

    public void CancelRotation() => _rotateKey = null;

    private void OnCtrlKey(KeyboardEvent args) {
        switch (args.Key) {
            case Key.C:
                editor.Copy();
                break;
            case Key.V:
                editor.Paste();
                break;
            case Key.Z when args.Shift:
            case Key.Y:
                Repeat(editor.Redo, args.Code);
                break;
            case Key.Z:
                Repeat(editor.Undo, args.Code);
                break;
        }
    }

    private bool OnShiftKey(Key key) {
        switch (key) {
            case Key.G:
                editor.ShowGrid = !editor.ShowGrid;
                return true;
            case Key.Q:
                editor.QualityObjects = !editor.QualityObjects;
                return true;
            default:
                return false;
        }
    }

    private void Repeat(Action action, Scancode key) {
        action();
        _repeated = action;
        _repeatedKey = key;
        _nextRepeat = Stage.GameTime.TotalMs + RepeatDelay;
    }

    private void MoveSelection(int x, int y) {
        if (editor.Tool.Id == ToolId.Select && editor.Map != null) {
            var direction = viewport.Camera.TurnToMap(new Vector2(x, y)); // diagonal while it's halfway between two sides
            editor.SelectionDrag.Move(editor.Map, new Vector2i((int)MathF.Round(direction.X), (int)MathF.Round(direction.Y)));
            editor.SelectionDrag.Stop();
        }
    }

    /// <summary> Binds what the mouse is over in the list, otherwise uses what's already bound </summary>
    private void OnNumber(int number) {
        if (elements.HoveredElement is { } hovered) {
            hotkeys.Bind(number, hovered.Type, hovered.Element);
        } else {
            hotkeys.Use(number);
        }
    }

    public void Update(Stage stage) {
        if (_repeated == null) {
            return;
        }

        if (!stage.Keyboard.IsKeyDown(_repeatedKey) || !stage.Keyboard.IsCtrlDown() || viewport.IsPressed) {
            _repeated = null;
        } else if (Stage.GameTime.TotalMs >= _nextRepeat) {
            _nextRepeat = Stage.GameTime.TotalMs + RepeatInterval;
            _repeated();
        }
    }
}
