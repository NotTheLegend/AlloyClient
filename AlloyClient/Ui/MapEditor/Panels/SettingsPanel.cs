using Alloy.UiLib.BuiltIn;

namespace AlloyClient.Ui.MapEditor.Panels;

public sealed class SettingsPanel : Container {

    private const int PaddingX = 7;
    private const int ContentY = 20;
    private const int Gap = 6;
    private const int ContentWidth = 118;
    private const int ZoomWidth = 40;
    private const int RotateGap = 4;

    public const int PanelWidth = ContentWidth + PaddingX * 2;
    public readonly int PanelHeight;

    private readonly MapViewport _viewport;
    private readonly LabeledInput _zoom;
    private readonly EditorSwitch[] _switches;
    private readonly DrawTypeSwitch _drawType;

    public SettingsPanel(Editor editor, MapViewport viewport) {
        _viewport = viewport;
        _zoom = new LabeledInput("Zoom", ZoomWidth, 4, ContentWidth - ZoomWidth - 3, 14);
        _switches = [
            new EditorSwitch("Grid", ContentWidth, () => editor.ShowGrid, value => editor.ShowGrid = value, color: EditorStyle.TitleColor),
            new EditorSwitch("Autosave", ContentWidth, () => editor.Autosave, value => editor.Autosave = value, color: EditorStyle.TitleColor),
            new EditorSwitch("Quality Tiles", ContentWidth, () => editor.QualityTiles, value => editor.QualityTiles = value, color: EditorStyle.TitleColor),
            new EditorSwitch("Quality Objects", ContentWidth, () => editor.QualityObjects, value => editor.QualityObjects = value, color: EditorStyle.TitleColor)
        ];

        _drawType = new DrawTypeSwitch(editor, ContentWidth);

        var content = new Container();
        content.X = PaddingX;
        var y = ContentY;
        Add(_zoom);
        Add(CreateRotateRow());
        foreach (var option in _switches) {
            Add(option);
        }

        Add(_drawType);
        PanelHeight = y + 3;

        AddChild(new DropShadowRect(EditorStyle.Shadow, PanelWidth, PanelHeight));
        AddChild(EditorStyle.CreateSlice(EditorStyle.SettingsBackground, PanelWidth, PanelHeight));

        var title = EditorStyle.CreateText("Settings", 9, EditorStyle.TitleColor);
        title.X = (PanelWidth - title.Width) / 2;
        title.Y = 2;
        AddChild(title);
        AddChild(content);
        return;

        void Add(Container option) {
            option.Y = y;
            content.AddChild(option);
            y += option.Height + Gap;
        }
    }

    private Container CreateRotateRow() {
        var row = new Container();
        var label = row.AddChild(EditorStyle.CreateText("Rotate", 13));
        var right = row.AddChild(new EditorButton(">", () => _viewport.Rotate(1), 13, title: "Rotate right", description: "Keybind: Alt"));
        var left = row.AddChild(new EditorButton("<", () => _viewport.Rotate(-1), 13, title: "Rotate left", description: "Keybind: Ctrl"));
        right.X = ContentWidth - right.Width;
        left.X = right.X - left.Width - RotateGap;
        label.Y = (right.Height - label.Height) / 2;
        return row;
    }

    public void Update() {
        foreach (var option in _switches) {
            option.Update();
        }

        _drawType.Update();

        if (!_zoom.IsFocused) {
            _zoom.SetValue(_viewport.Zoom.ToString());
        } else if (_zoom.Number > 0) {
            _viewport.SetZoom(_zoom.Number);
        }
    }
}
