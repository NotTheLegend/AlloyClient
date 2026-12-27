using System.Threading.Tasks;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Assets;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Graphics;

namespace AlloyClient.Ui.Screens;

public class LoadingScreen : ScreenBase {

    private const int MinLoadingTime = 2000;

    private readonly SimpleText _loadingText;
    private readonly SimpleText _dotsText;
    private readonly Timer _dotsTimer = new(400);
    
    public LoadingScreen(bool isRetry = false) : base(ScreenBaseType.Loading) {
        _loadingText = CreateText("Loading");
        _loadingText.Anchor = UiAnchor.Middle;
        _loadingText.X = Settings.DefaultScreenWidth / 2;
        _loadingText.Y = Settings.DefaultScreenHeight - MenuBar.CenterY;
        AddChild(_loadingText);
        
        _dotsText = CreateText("");
        _dotsText.Anchor = UiAnchor.MiddleLeft;
        _dotsText.X = _loadingText.X - _loadingText.Width / 2 + (int)(_loadingText.TextWidth * _loadingText.ScaleX);
        _dotsText.Y = Settings.DefaultScreenHeight - MenuBar.CenterY;
        AddChild(_dotsText);

        _dotsTimer.AddEventListener(TimerEvent.Timer, () => _dotsText.SetText(new string('.', _dotsTimer.CurrentCount % 4)));
        _dotsTimer.Start();
        AddEventListener(Event.RemovedFromStage, _dotsTimer.Stop);
        
        AddEventListener(Task.WhenAll(
            AppRequests.Startup(),
            isRetry ? Task.CompletedTask : AssetParser.LoadAssetsAsync(),
            Task.Delay(MinLoadingTime)
        ), () => { ScreenManager.FadeToScreen(new TitleScreen(), Easing.SineInOut, 1000); });
    }

    protected override void OnResize(ResizeEvent args) {
        base.OnResize(args);
        _loadingText.Scale = Stage.ScreenScale;
        _loadingText.X = Stage.StageWidth / 2;
        _loadingText.Y = Stage.StageHeight - (int)(MenuBar.CenterY * Stage.ScreenScale.Y);
        
        _dotsText.Scale = Stage.ScreenScale;
        _dotsText.X = _loadingText.X - _loadingText.Width / 2 + (int)(_loadingText.TextWidth * _loadingText.ScaleX);
        _dotsText.Y = Stage.StageHeight - (int)(MenuBar.CenterY * Stage.ScreenScale.Y);
    }

    private static SimpleText CreateText(string text) {
        var txt = new SimpleText(new TextConfig {
            Text = text,
            FontSize = 40,
            FontType = FontType.Bold,
            GlowStyle = new GlowStyle(Color.Black, 4),
            Color = Color.RGB(0xFFFFFF)
        });
        return txt;
    }
}