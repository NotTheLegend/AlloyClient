using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class CutEdgePanel : Shape {

    private readonly uint _fill;
    private readonly float _cut;

    public CutEdgePanel(uint fill, uint outline, float outlineWidth, float cut) {
        _fill = fill;
        _cut = cut;
        Graphics.SetOutline(outlineWidth, outline);
    }

    public void Resize(int width, int height) {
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
