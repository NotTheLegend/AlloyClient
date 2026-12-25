using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class Slider : Sprite {

    private const int TrackHeight = 6;
    private const int HandleWidth = 9;
    private const float FocusStep = 0.05f; // of the whole range

    public float Value { get; private set; }

    private readonly int _range;
    private readonly float _min;
    private readonly float _max;
    private readonly ColorRect _fill;
    private readonly ColorRect _handle;
    private bool _isDragging;

    public Slider(int width, int height, float min, float max) {
        _range = width - HandleWidth;
        _min = min;
        _max = max;
        MouseChildren = false;
        TabEnabled = true;

        var trackY = (height - TrackHeight) / 2;
        AddChild(new ColorRect(new ColorRectConfig { Width = width, Height = height, Alpha = 0f })); // so the track doesn't have to be hit exactly
        AddChild(new ColorRect(new ColorRectConfig { Y = trackY, Width = width, Height = TrackHeight, Color = Color.RGB(0x444444) }));
        _fill = AddChild(new ColorRect(new ColorRectConfig { Y = trackY, Height = TrackHeight, Color = Color.RGB(0x9B9B9B) }));
        _handle = AddChild(new ColorRect(new ColorRectConfig { Width = HandleWidth, Height = height, Color = Color.RGB(0xB3B3B3) }));

        AddEventListener(MouseEvent.MouseOver, () => _handle.SetColor(Color.White));
        AddEventListener(MouseEvent.MouseOut, () => _handle.SetColor(Color.RGB(0xB3B3B3)));
        AddEventListener(MouseEvent.LeftDown, StartDragging);
        AddEventListener(FocusEvent.FocusMove, OnFocusMove);
        AddEventListener(Event.RemovedFromStage, StopDragging);

        SetValue(min);
    }

    public void SetValue(float value) {
        Value = Math.Clamp(value, _min, _max);
        _handle.X = (int)MathF.Round(_range * (Value - _min) / (_max - _min));
        _fill.Resize(_handle.X, TrackHeight);
    }

    private void StartDragging() {
        _isDragging = true;
        Stage.AddEventListener(MouseEvent.MouseMove, OnMouseMove, true);
        Stage.AddEventListener(MouseEvent.LeftUp, StopDragging, true);
        SetFromMouse();
    }

    private void StopDragging() {
        if (!_isDragging) {
            return;
        }

        _isDragging = false;
        Stage.RemoveEventListener(MouseEvent.MouseMove, OnMouseMove, true);
        Stage.RemoveEventListener(MouseEvent.LeftUp, StopDragging, true);
    }

    private void OnMouseMove(MouseEvent args) {
        args.StopImmediatePropagation();
        SetFromMouse();
    }

    private void OnFocusMove(FocusEvent args) {
        if (args.Direction is not (FocusDirection.Left or FocusDirection.Right)) {
            return;
        }

        args.StopPropagation();
        var step = (_max - _min) * FocusStep;
        SetValue(Value + (args.Direction == FocusDirection.Left ? -step : step));
        DispatchEvent(new Event(Event.Changed));
    }

    private void SetFromMouse() {
        var position = (GetRelativeMousePosition().X - HandleWidth / 2f) / (float)_range;
        SetValue(_min + (_max - _min) * position);
        DispatchEvent(new Event(Event.Changed));
    }
}
