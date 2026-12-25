using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Screens.Components;

namespace AlloyClient.Ui.Screens;

public enum ScreenBaseType {
    Loading,
    Title,
    Other
}

public abstract class ScreenBase : Screen {

    private readonly ScreenGraphic _background;
    private readonly DarkenOverlay _darkenOverlay = new();
    private readonly MusicButton _musicButton = new(new MusicButtonConfig { X = 7, Y = 7, Width = 32, Height = 32 });
    protected readonly AccountOverlay Overlay;
    
    protected ScreenBase(ScreenBaseType baseType = ScreenBaseType.Other) {
        _background = new ScreenGraphic(baseType == ScreenBaseType.Title);
        AddChild(_background);
        
        if (baseType == ScreenBaseType.Other) {
            AddChild(_darkenOverlay);
        }
        
        AddChild(_musicButton);
        
        //Todo guild/stars

        Overlay = new AccountOverlay(baseType == ScreenBaseType.Title);
        Overlay.X = Settings.DefaultScreenWidth - 10;
        Overlay.Y = 10;
        Overlay.Anchor = UiAnchor.TopRight;

        _musicButton.TabIndex = Overlay.TabIndex = 1; // after the screen itself

        if (baseType != ScreenBaseType.Loading) {
            AddChild(Overlay);
        }
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        _background.OnResize(args);
        _darkenOverlay.OnResize(args);
        _musicButton.Scale = scale;
        Overlay.Scale = scale;
        Overlay.X = (int)(Stage.StageWidth - 10 * scale.X);
    }
}