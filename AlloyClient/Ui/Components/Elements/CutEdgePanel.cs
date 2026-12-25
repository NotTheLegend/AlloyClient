using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class CutEdgePanel : Shape {

    private readonly float _outlineWidth;
    private readonly float _cut;
    private uint _fill;
    private int _width;
    private int _height;

    public CutEdgePanel(uint fill, uint outline, float outlineWidth, float cut, float glowWidth = 0f) {
        _fill = fill;
        _outlineWidth = outlineWidth;
        _cut = cut;
        Graphics.SetOutline(outlineWidth, outline);
        Graphics.SetGlow(glowWidth, 0x000000, 0.5f);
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
        g.MoveTo(_cut, 0);
        g.LineTo(width - _cut, 0);
        g.LineTo(width, _cut);
        g.LineTo(width, height - _cut);
        g.LineTo(width - _cut, height);
        g.LineTo(_cut, height);
        g.LineTo(0, height - _cut);
        g.LineTo(0, _cut);
        g.EndFill();
    }
}
