using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Buttons;

public sealed class CutEdgeButton : Sprite {

    public const int ButtonHeight = 36;

    private readonly CutEdgeRect _background;

    public CutEdgeButton(string text, int width, int height = ButtonHeight, float fontSize = 21) {
        MouseChildren = false;
        TabEnabled = true;

        _background = AddChild(new CutEdgeRect(new CutEdgeConfig { Width = width, Height = height, CutX = 5, CutY = 5, Color = Color.White }));
        AddChild(new SimpleText(new TextConfig {
            Text = text, Y = height * 2 / 9, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(0x363636), MaxWidth = width, Layout = new TextLayout(TextAlign.Center)
        }));

        AddEventListener(MouseEvent.MouseOver, () => _background.SetColor(Color.RGB(0xFFDC85)));
        AddEventListener(MouseEvent.MouseOut, () => _background.SetColor(Color.White));
    }

    public void SetState(bool enabled) {
        MouseEnabled = enabled;
        _background.SetColor(enabled ? Color.White : Color.RGB(0x7F7F7F));
    }
}
