using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Buttons;

public sealed class ArrowButton : Sprite {

    public const int ButtonWidth = 21;
    public const int ButtonHeight = 16;

    private readonly bool _isUp;

    public ArrowButton(bool isUp) {
        _isUp = isUp;
        TabEnabled = true;
        AddEventListener(MouseEvent.MouseOver, () => Fill(0xFFDC85));
        AddEventListener(MouseEvent.MouseOut, () => Fill(0xFFFFFF));
        Fill(0xFFFFFF);
    }

    private void Fill(uint color) {
        var top = _isUp ? ButtonHeight : 0;
        var g = Graphics;
        g.Clear();
        g.BeginFill(color);
        g.MoveTo(0, top);
        g.LineTo(ButtonWidth, top);
        g.LineTo(ButtonWidth / 2f, ButtonHeight - top);
        g.LineTo(0, top);
        g.EndFill();
    }
}
