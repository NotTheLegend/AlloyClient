using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Graphics;

/// <summary> Goes behind the buttons at the bottom of a screen </summary>
public sealed class MenuBar : Shape {

    public const int CenterY = 50; // from the bottom of the screen, the buttons are on it too

    private const int BarHeight = 70;

    public MenuBar() {
        MouseEnabled = false;
        Graphics.SetGlow(16, 0x000000, 0.5f);
    }

    public void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        Scale = scale;
        Y = args.Height - (int)((CenterY + BarHeight / 2) * scale.Y);

        Graphics.Clear();
        Graphics.BeginFill(0x545454);
        Graphics.DrawRect(0, 0, MathF.Ceiling(args.Width / scale.X), BarHeight);
        Graphics.EndFill();
    }
}
