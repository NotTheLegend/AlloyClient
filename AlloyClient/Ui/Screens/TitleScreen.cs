using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Screens;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Graphics;

namespace AlloyClient.Ui.Screens;

public class TitleScreen : ScreenBase {
    
    public const int PlayFontSize = 57;
    public const int FontSize = 35;
    private const int ButtonsY = 56;
    private const int TextY = -14;
    
    private readonly Container _container = new();
    private readonly DarkenOverlay _darkenOverlay = new();

    private readonly int _playX;
    
    public TitleScreen() : base(ScreenBaseType.Title) {
        Overlay.EnableManagement(true);
        
        var editor = new MenuBarButton("editor", FontSize, () => { });
        editor.Y = TextY;
        _container.AddChild(editor);
        
        var servers = new MenuBarButton("servers", FontSize, () => ScreenManager.FadeTo(new ServerSelectScreen()));
        servers.Y = TextY;
        servers.X = editor.Width + 50;
        _container.AddChild(servers);
        
        var play = new MenuBarButton("play", PlayFontSize, OnPlay, true);
        play.Anchor = UiAnchor.Middle;
        play.X = servers.X + servers.Width + play.Width / 2 + 50;
        _container.AddChild(play);
        
        var legends = new MenuBarButton("legends", FontSize, () => ScreenManager.FadeTo(new LegendsScreen()));
        legends.Y = TextY;
        legends.X = play.X + play.Width / 2 + 50;
        _container.AddChild(legends);
        
        var exit = new MenuBarButton("exit", FontSize, () => Main.OnQuit.Dispatch());
        exit.Y = TextY;
        exit.X = legends.X + legends.Width + 50;
        _container.AddChild(exit);
        
        _playX = play.X;
        AddChild(_container);
        
        CheckForAppFailure();
    }

    protected override void OnResize(ResizeEvent args) {
        _container.Scale = Stage.ScreenScale;
        _container.X = Stage.StageWidth / 2 - (int)(_playX * Stage.ScreenScale.X);
        _container.Y = Stage.StageHeight - (int)(ButtonsY * Stage.ScreenScale.Y);
        _darkenOverlay.OnResize(args);
        base.OnResize(args);
    }

    private void OnPlay() {
        if (GlobalData.Contains<LoginData>()) {
            ScreenManager.FadeTo(new CharacterListScreen());
        } else {
            Overlay.OpenLogin();
        }
    }

    private void CheckForAppFailure() {
        if (!GlobalData.TryRemove<AppRequestFailedFlag>(out var data)) {
            return;
        }

        AddChild(_darkenOverlay);
        
        DialogManager.Enqueue(new RetryLoadDialog(data.Message)); 
    }
}