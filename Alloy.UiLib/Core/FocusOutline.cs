using Alloy.Common;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Core;

internal sealed class FocusOutline : Shape {

    private const int Margin = 5;
    private const int Thickness = 2;

    private Vector2i _size;

    public FocusOutline() {
        Graphics.SetOutline(Thickness, 0xFFDC85);
        Graphics.SetGlow(4, 0x000000, 0.5f);
    }

    public void Follow(DisplayObject target, Vector2 scale) {
        var bounds = target.GetBounds(null);
        Scale = scale;
        X = bounds.Min.X - (int)(Margin * scale.X);
        Y = bounds.Min.Y - (int)(Margin * scale.Y);
        Alpha = target.StageAlpha;
        Resize(new Vector2i((int)(bounds.Size.X / scale.X), (int)(bounds.Size.Y / scale.Y)) + new Vector2i(Margin * 2));
        UpdateState(false, ObjectState.Default, DisplayState.Default);
    }

    private void Resize(Vector2i size) {
        if (size == _size) {
            return;
        }

        _size = size;
        Graphics.Clear();
        Graphics.BeginFill(Color.Transparent);
        Graphics.DrawRect(0, 0, size.X, size.Y);
        Graphics.EndFill();
    }
}
