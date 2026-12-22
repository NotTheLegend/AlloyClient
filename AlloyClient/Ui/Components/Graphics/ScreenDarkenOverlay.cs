using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Graphics;

public class ScreenDarkenOverlay : Sprite { // TODO: something :/
    
    private readonly ColorRect _darken = new ColorRect(new ColorRectConfig { Width = Settings.DefaultScreenWidth, Height = Settings.DefaultScreenHeight, Color = Color.RGB(0x2B2B2B), Alpha = 0.8f, MouseEnabled = true});

    public ScreenDarkenOverlay() {
        AddChild(_darken);
    }

    public void OnResize(ResizeEvent args) {
        _darken.Resize(args.Width, args.Height);
    }
}