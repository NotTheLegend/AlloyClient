using Alloy.UiLib.BuiltIn;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> The dark background behind most of the small panels, with some space around what's in it </summary>
public sealed class PanelBox : Container {

    private const int Margin = 4;

    private readonly NineSliceRect _background = EditorStyle.CreateSlice(EditorStyle.PanelBackground, 0, 0, EditorStyle.PanelAlpha);

    public PanelBox() {
        MouseChildren = false;
        _background.X = _background.Y = -Margin;
        AddChild(_background);
    }

    public void Resize(int width, int height) => _background.Resize(width + Margin * 2, height + Margin * 2);
}
