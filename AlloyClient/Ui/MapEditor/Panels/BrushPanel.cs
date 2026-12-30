using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.MapEditor.Tools;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> The settings of the brush, for the tools that have a size </summary>
public sealed class BrushPanel : Container {

    private const int PaddingX = 5;
    private const int PaddingY = 6;
    private const int Gap = 2;
    private const int LabelWidth = 50;
    private const int InputWidth = 32;
    private const float FontSize = 12;

    private readonly Editor _editor;
    private readonly NineSliceRect _background = EditorStyle.CreateSlice(EditorStyle.PanelBackground, 0, 0, EditorStyle.PanelAlpha);

    private readonly SimpleText _shape = EditorStyle.CreateText("Shape: Random", FontSize);
    private readonly EditorSwitch _replace;
    private readonly LabeledInput _size = new("Size: ", InputWidth, 2, LabelWidth, FontSize);
    private readonly LabeledInput _chance = new("Chance: ", InputWidth, 3, LabelWidth, FontSize);

    public int PanelWidth { get; private set; }

    public BrushPanel(Editor editor) {
        _editor = editor;
        _replace = new EditorSwitch("Replace", LabelWidth + InputWidth, () => editor.Brush.Replace, value => editor.Brush.Replace = value, FontSize);

        AddChild(_background);
        foreach (var option in (DisplayObject[])[_shape, _chance, _replace, _size]) {
            option.X = PaddingX;
            AddChild(option);
        }

        Refresh();
    }

    public void Refresh() {
        Visible = _editor.Tool.HasSize;
        _shape.Visible = _chance.Visible = _editor.Tool.Id == ToolId.Shape;

        var y = PaddingY;
        var width = 0;
        foreach (var option in (DisplayObject[])[_shape, _chance, _replace, _size]) {
            if (option.Visible) {
                option.Y = y;
                y += option.Height + Gap;
                width = Math.Max(width, option.Width);
            }
        }

        PanelWidth = width + PaddingX * 2;
        _background.Resize(PanelWidth, y + PaddingY - Gap);
    }

    public void Update() {
        _replace.Update();

        // Whatever is typed is used immediately, but it can also change without these
        if (!_size.IsFocused) {
            _size.SetValue(_editor.Brush.Size.ToString());
        } else if (_size.Value != "") { // 0 is a single tile
            _editor.Brush.SetSize(_size.Number);
        }

        if (!_chance.IsFocused) {
            _chance.SetValue(_editor.Brush.Chance.ToString());
        } else if (_chance.Number > 0) {
            _editor.Brush.SetChance(_chance.Number);
        }
    }
}
