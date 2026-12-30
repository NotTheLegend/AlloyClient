using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Graphics;

namespace AlloyClient.Ui.Screens;

public class TitleScreen : ScreenBase {
    
    public const int PlayFontSize = 57;
    public const int FontSize = 35;
    private const int TextY = -14;
    
    private readonly Container _container = new();

    private readonly MenuBarButton _play;
    
    public TitleScreen() : base(ScreenBaseType.Title) {
        Overlay.EnableManagement(true);
        
        var editor = new MenuBarButton("editor", FontSize, () => ScreenManager.FadeTo(new EditorScreen()));
        editor.Y = TextY;
        _container.AddChild(editor);
        
        var credits = new MenuBarButton("credits", FontSize, () => ScreenManager.FadeTo(new CreditsScreen()));
        credits.Y = TextY;
        credits.X = editor.Width + 50;
        _container.AddChild(credits);
        
        var servers = new MenuBarButton("servers", FontSize, () => ScreenManager.FadeTo(new ServerSelectScreen()));
        servers.Y = TextY;
        servers.X = credits.X + credits.Width + 50;
        _container.AddChild(servers);
        
        _play = new MenuBarButton("play", PlayFontSize, OnPlay, true);
        _play.Anchor = UiAnchor.Middle;
        _play.TabIndex = -1;
        _play.X = servers.X + servers.Width + _play.Width / 2 + 50;
        _container.AddChild(_play);
        
        var legends = new MenuBarButton("legends", FontSize, () => ScreenManager.FadeTo(new LegendsScreen()));
        legends.Y = TextY;
        legends.X = _play.X + _play.Width / 2 + 50;
        _container.AddChild(legends);
        
        var exit = new MenuBarButton("exit", FontSize, () => Main.OnQuit.Dispatch());
        exit.Y = TextY;
        exit.X = legends.X + legends.Width + 50;
        _container.AddChild(exit);
        
        AddChild(_container);
        
        CheckForAppFailure();
    }

    protected override void OnResize(ResizeEvent args) {
        _container.Scale = Stage.ScreenScale;
        _container.X = Stage.StageWidth / 2 - (int)(_play.X * Stage.ScreenScale.X);
        _container.Y = Stage.StageHeight - (int)(MenuBar.CenterY * Stage.ScreenScale.Y);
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

        DialogManager.Enqueue(new RetryLoadDialog(data.Message)); 
    }
}