using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> Something that's either on or off </summary>
public sealed class EditorSwitch : Container {

    private const int IconWidth = 23;
    private const int IconHeight = 15;

    private readonly Func<bool> _get;
    private readonly ObjectRect _enabled = EditorStyle.CreateIcon(EditorStyle.EnabledIcon, IconWidth, IconHeight);
    private readonly ObjectRect _disabled = EditorStyle.CreateIcon(EditorStyle.DisabledIcon, IconWidth, IconHeight);

    /// <param name="width"> The icon is at the end of it </param>
    public EditorSwitch(string text, int width, Func<bool> get, Action<bool> set, float fontSize = 14, uint color = EditorStyle.TextColor) {
        _get = get;
        MouseChildren = false;

        var label = EditorStyle.CreateText(text, fontSize, color);
        AddChild(new ColorRect(new ColorRectConfig { Width = width, Height = Math.Max(label.Height, IconHeight), Alpha = 0 })); // the gap can be clicked too
        AddChild(label);

        foreach (var icon in (ObjectRect[])[_enabled, _disabled]) {
            icon.X = width - IconWidth;
            icon.Y = (Math.Max(label.Height, IconHeight) - IconHeight) / 2;
            AddChild(icon);
        }

        EditorStyle.AddHover(this, label, _enabled, _disabled);
        AddEventListener(MouseEvent.LeftClick, () => set(!get()));
        Update();
    }

    /// <summary> There are keys for some of them, so it always looks at the actual value </summary>
    public void Update() {
        _enabled.Visible = _get();
        _disabled.Visible = !_enabled.Visible;
    }
}
