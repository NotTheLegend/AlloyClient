using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class CutEdgePanel : Shape {

    private readonly float _outlineWidth;
    private readonly float _cut;
    private uint _fill;
    private int _width;
    private int _height;

    public CutEdgePanel(uint fill, uint outline, float outlineWidth, float cut, DropShadow shadow = default) {
        _fill = fill;
        _outlineWidth = outlineWidth;
        _cut = cut;
        Graphics.SetOutline(outlineWidth, outline);
        Graphics.SetDropShadow(shadow);
    }

    public void SetColors(uint fill, uint outline) {
        _fill = fill;
        Graphics.SetOutline(_outlineWidth, outline);
        Resize(_width, _height);
    }

    public void Resize(int width, int height) {
        _width = width;
        _height = height;
        var g = Graphics;
        g.Clear();
        g.BeginFill(_fill);
        g.DrawCutRect(0, 0, width, height, _cut);
        g.EndFill();
    }
}
