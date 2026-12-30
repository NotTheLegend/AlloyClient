using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> Whether grounds, objects or regions are edited </summary>
public sealed class DrawTypeSwitch : Container {

    private const int RowHeight = 19;
    private const int TextX = 6;

    private static readonly DrawType[] Types = [DrawType.Ground, DrawType.Objects, DrawType.Regions];

    private readonly Brush _brush;
    private readonly SimpleText[] _labels = new SimpleText[Types.Length];
    private readonly NineSliceRect _selection;
    private DrawType? _shown;

    public DrawTypeSwitch(Editor editor, int width) {
        _brush = editor.Brush;
        AddChild(EditorStyle.CreateSlice(EditorStyle.SwitchBackground, width, RowHeight * Types.Length));
        _selection = AddChild(EditorStyle.CreateSlice(EditorStyle.SelectorSelection, width, RowHeight));

        for (var i = 0; i < Types.Length; i++) {
            var type = Types[i];
            var row = new Container { Y = i * RowHeight, MouseChildren = false };
            row.AddChild(new ColorRect(new ColorRectConfig { Width = width, Height = RowHeight, Alpha = 0 }));
            var label = _labels[i] = EditorStyle.CreateText(type.ToString(), 13, EditorStyle.ButtonColor);
            label.X = TextX;
            label.Y = (RowHeight - label.Height) / 2;
            row.AddChild(label);
            row.AddEventListener(MouseEvent.LeftClick, () => _brush.DrawType = type);
            AddChild(row);
        }

        Update();
    }

    public void Update() {
        if (_shown == _brush.DrawType) {
            return;
        }

        _shown = _brush.DrawType;
        for (var i = 0; i < Types.Length; i++) {
            _labels[i].SetColor(Color.RGB(Types[i] == _shown ? EditorStyle.TitleColor : EditorStyle.ButtonColor));
        }

        _selection.Y = (int)_brush.DrawType * RowHeight;
    }
}
