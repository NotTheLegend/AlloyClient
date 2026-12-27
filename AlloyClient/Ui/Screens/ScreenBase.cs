using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Screens.Components;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens;

public enum ScreenBaseType {
    Loading,
    Title,
    Options,
    Other
}

public abstract class ScreenBase : Screen {

    private const int ButtonSize = 32;
    private const int ButtonGap = 8;

    private readonly ScreenGraphic _background;
    private readonly DarkenOverlay _darkenOverlay = new();
    private readonly MenuBar _menuBar = new();
    private readonly Container _topLeft = new(new ContainerConfig { X = 7, Y = 7 });
    protected readonly AccountOverlay Overlay;
    
    protected ScreenBase(ScreenBaseType baseType = ScreenBaseType.Other) {
        _background = new ScreenGraphic(baseType == ScreenBaseType.Title);
        AddChild(_background);
        
        if (baseType is ScreenBaseType.Options or ScreenBaseType.Other) {
            AddChild(_darkenOverlay);
        }
        
        AddChild(_menuBar);
        var hasOptions = baseType != ScreenBaseType.Loading; // it goes on to the title by itself
        if (hasOptions) {
            _topLeft.AddChild(new IconButton(new IconButtonConfig {
                Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 5, 1), Width = ButtonSize, Height = ButtonSize, Tooltip = "Open the options", OnClick = () => ScreenManager.FadeTo(new OptionScreen(this))
            }));
        }
        _topLeft.AddChild(new MusicButton(new MusicButtonConfig { X = hasOptions ? ButtonSize + ButtonGap : 0, Width = ButtonSize, Height = ButtonSize }));

        Overlay = new AccountOverlay(baseType == ScreenBaseType.Title);
        Overlay.X = Settings.DefaultScreenWidth - 10;
        Overlay.Y = 10;
        Overlay.Anchor = UiAnchor.TopRight;

        _topLeft.TabIndex = Overlay.TabIndex = 1; // after the screen itself

        if (baseType != ScreenBaseType.Options) {
            AddChild(_topLeft);
        }

        if (baseType is ScreenBaseType.Title or ScreenBaseType.Other) {
            AddChild(Overlay);
            _topLeft.AddChild(new RankOverlay()).X = (ButtonSize + ButtonGap) * 2;
        }
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        _background.OnResize(args);
        _darkenOverlay.OnResize(args);
        _menuBar.OnResize(args);
        _topLeft.Scale = scale;
        Overlay.Scale = scale;
        Overlay.X = (int)(Stage.StageWidth - 10 * scale.X);
    }
}