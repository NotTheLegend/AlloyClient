using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;

namespace Alloy.UiLib.BuiltIn;

/// <summary>
/// Shadow all around an element, like Flash's <c>new DropShadowFilter(0, 0, color, alpha, blur, blur)</c>.
/// <list type="bullet">
/// <item>Anything drawn with <see cref="VectorGraphics"/>: <see cref="VectorGraphics.SetDropShadow"/>, it follows the shape</item>
/// <item>Anything else (images, slices, containers): a <see cref="DropShadowRect"/> behind it</item>
/// </list>
/// The default value has no shadow
/// </summary>
/// <param name="Blur">Flash's blurX and blurY</param>
public readonly record struct DropShadow(float Blur, Color Color) {

    public DropShadow(float blur, uint rgb = 0, float alpha = 1f) : this(blur, Color.RGB(rgb, alpha)) { }

    // Flash's blur is at half strength on the edge and fades linearly over half its size. Ours fades quadratically,
    // so it has to be 1.5 times wider to be as dark overall
    internal float Width => Blur * 0.75f;

    internal Color EdgeColor => new(Color, Color.A / 2);
}

/// <summary>
/// The <see cref="DropShadow"/> of a rectangle, for elements that can't draw their own. Add it before the element, with the same position and size.
/// It's also filled, so it shows through translucent elements, like in Flash
/// </summary>
public sealed class DropShadowRect : Shape {

    private readonly Color _fill;
    private readonly float _cut;

    /// <param name="cut">Size of the element's cut corners</param>
    public DropShadowRect(DropShadow shadow, int width = 0, int height = 0, float cut = 0f) {
        _fill = shadow.EdgeColor;
        _cut = cut;
        MouseEnabled = false;
        Graphics.SetDropShadow(shadow);
        Resize(width, height);
    }

    public void Resize(int width, int height) {
        Graphics.Clear();
        Graphics.BeginFill(_fill);
        Graphics.DrawCutRect(0, 0, width, height, _cut);
        Graphics.EndFill();
    }
}
