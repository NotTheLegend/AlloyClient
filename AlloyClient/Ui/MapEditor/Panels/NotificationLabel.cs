using Alloy.UiLib.BuiltIn;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> Says what just happened, then slowly disappears </summary>
public sealed class NotificationLabel : Container {

    private const int MaxWidth = 400;

    private readonly PanelBox _box = new();
    private readonly SimpleText _text = EditorStyle.CreateText("", 18, 0xFFFFFF, false, MaxWidth);
    private double _duration;
    private double _elapsed;

    public int PanelWidth => _text.Width;

    public NotificationLabel() {
        Visible = false;
        MouseEnabled = MouseChildren = false; // it's over the map
        AddChild(_box);
        AddChild(_text);
    }

    public void Show(string text, int duration) {
        _duration = duration;
        _elapsed = 0;
        _text.SetText(text);
        _box.Resize(_text.Width, _text.Height);
        Alpha = 1;
        Visible = true;
    }

    public void Update(double elapsedMs) {
        if (!Visible) {
            return;
        }

        _elapsed += elapsedMs;
        Visible = _elapsed < _duration;
        Alpha = 1 - (float)(_elapsed / _duration);
    }
}
