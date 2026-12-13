using AlloyClient.Game.Components.Options.Ui;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public class SliderOption : Option {
    private const int BoxWidth = KeyCodeBox.BoxWidth;
    private const int BoxHeight = KeyCodeBox.BoxHeight;
    private const int TrackX = 10;
    private const int TrackWidth = BoxWidth - TrackX * 2;
    private const int TrackHeight = 4;
    private const int HandleWidth = 6;
    private const int HandleHeight = 18;

    private readonly ValueSetting<float> _setting;
    private readonly Action<float> _sliderCallback;

    private readonly ColorRect _background;
    private readonly ColorRect _fill;
    private readonly ColorRect _handle;
    private bool _dragging;

    public SliderOption(ValueSetting<float> setting, string text, Action<float> sliderCallback) : base(setting, text, null) {
        HitboxType = CollisionType.Custom;
        MouseEnabled = true;
        MouseChildren = false;

        _setting = setting;
        _sliderCallback = sliderCallback;

        _background = new ColorRect(new ColorRectConfig { Width = BoxWidth, Height = BoxHeight, Color = Color.RGB(0x444444) });
        AddChild(_background);

        AddChild(new ColorRect(new ColorRectConfig { X = TrackX, Y = (BoxHeight - TrackHeight) / 2, Width = TrackWidth, Height = TrackHeight, Color = Color.RGB(0x1F1F1F) }));

        _fill = new ColorRect(new ColorRectConfig { X = TrackX, Y = (BoxHeight - TrackHeight) / 2, Height = TrackHeight, Color = Color.RGB(0xFFFFFF) });
        AddChild(_fill);

        _handle = new ColorRect(new ColorRectConfig { Y = (BoxHeight - HandleHeight) / 2, Width = HandleWidth, Height = HandleHeight, Color = Color.RGB(0xFFFFFF) });
        AddChild(_handle);

        AddEventListener(MouseEvent.MouseOver, () => _background.SetColor(Color.RGB(11776947)));
        AddEventListener(MouseEvent.MouseOut, () => _background.SetColor(Color.RGB(4473924)));
        AddEventListener(MouseEvent.LeftDown, OnLeftDown);
        AddEventListener(Event.RemovedFromStage, StopDragging);

        Refresh();
    }

    public override void Refresh() {
        SetVisualValue(_setting.Value);
    }

    public override void SetDisabled(bool val) {
        _disabled = val;
        // TODO: SetDisabled for SliderOption
    }

    protected override bool CustomHitbox(Vector2i pos) {
        return pos.X > 0 && pos.X < BoxWidth && pos.Y > 0 && pos.Y < BoxHeight;
    }

    private void OnLeftDown() {
        if (_disabled) {
            return;
        }

        _dragging = true;
        Stage.AddEventListener(MouseEvent.MouseMove, OnMouseMove, true);
        Stage.AddEventListener(MouseEvent.LeftUp, OnLeftUp, true);
        SetFromMouse();
    }

    private void OnMouseMove(MouseEvent args) {
        args.StopImmediatePropagation();
        SetFromMouse();
    }

    private void OnLeftUp(MouseEvent args) {
        args.StopImmediatePropagation();
        StopDragging();
    }

    private void StopDragging() {
        if (!_dragging) {
            return;
        }

        _dragging = false;
        Stage.RemoveEventListener(MouseEvent.MouseMove, OnMouseMove, true);
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnLeftUp, true);
    }

    private void SetFromMouse() {
        var value = Math.Clamp((GetRelativeMousePosition().X - TrackX) / (float) TrackWidth, 0f, 1f);
        _setting.Set(value);
        SetVisualValue(value);
        _sliderCallback?.Invoke(value);
    }

    private void SetVisualValue(float value) {
        var filled = (int) MathF.Round(TrackWidth * Math.Clamp(value, 0f, 1f));
        _fill.Resize(filled, TrackHeight);
        _handle.X = TrackX + filled - HandleWidth / 2;
    }
}