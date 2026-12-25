using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public abstract class NewsView : Sprite {

    private const uint OverColor = 0xFFC800;

    protected NewsView(NewsItem item) {
        MouseChildren = false;

        if (!WebUtils.IsUrl(item.Link) && !item.IsDeath) {
            return;
        }

        TabEnabled = true;
        AddEventListener(MouseEvent.MouseOver, () => SetTextColor(OverColor));
        AddEventListener(MouseEvent.MouseOut, ResetTextColor);
        AddEventListener(MouseEvent.LeftClick, () => WebUtils.OpenInBrowser(item.Link));
    }

    protected abstract void SetTextColor(uint color);

    protected abstract void ResetTextColor();

    protected SimpleText AddText(string text, int x, int y, int fontSize, FontType fontType, uint color, int maxWidth = -1) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = y, FontSize = fontSize, FontType = fontType, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = maxWidth
    }));
}