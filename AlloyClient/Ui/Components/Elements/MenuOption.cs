using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Elements;

/// <summary> Something to click in a popup menu </summary>
public sealed class MenuOption : Sprite {

    public const int OptionWidth = 154;
    public const int OptionHeight = 28;

    public bool IsDark { get; set { field = value; UpdateColor(); } }

    private readonly ObjectRect _icon;
    private readonly SimpleText _text;

    private bool _hover;

    public MenuOption(string sheet, int icon, string text, Action onClick) {
        AddChild(new ColorRect(new ColorRectConfig { Width = OptionWidth, Height = OptionHeight, Alpha = 0f })); // hit area
        _icon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas(sheet, icon), Width = OptionHeight, Height = OptionHeight }));
        _text = AddChild(new SimpleText(new TextConfig {
            Text = text, FontSize = 18, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 0.5f), X = 34, Y = 4
        }));

        MouseChildren = false;
        AddEventListener(MouseEvent.MouseOver, () => SetHover(true));
        AddEventListener(MouseEvent.MouseOut, () => SetHover(false));
        AddEventListener(MouseEvent.LeftClick, onClick);
    }

    private void SetHover(bool hover) {
        _hover = hover;
        UpdateColor();
    }

    private void UpdateColor() {
        var transform = IsDark ? Transforms.Dark : _hover ? Transforms.Bright : Transforms.Default;
        _icon.ColorTransformation = transform;
        _text.ColorTransformation = transform;
    }
}
