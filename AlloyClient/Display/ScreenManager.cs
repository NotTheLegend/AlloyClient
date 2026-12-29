using AlloyClient.Game;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.Engine;
using AlloyClient.Ui.Components;
using OpenTK.Platform;

namespace AlloyClient.Display;

public sealed class ScreenManager : UiContainer {
    private static ScreenManager _instance;
    public static readonly FadeScreen FadeScreen = new(Color.Black);

    private static Screen _prevScreen;
    private static Screen _currScreen = FadeScreen;
    private static Screen _nextScreen; // only while the current one fades out

    public static bool IsInGame => _currScreen is GameScreen;

    public ScreenManager() {
        _instance = this;
        FadeScreen.Visible = false;
        _instance.AddChild(FadeScreen);
    }

    protected override void OnAddedToStage() {
        Stage.AddEventListener(KeyboardEvent.KeyUp, OnKeyUp);
    }

    protected override void OnRemovedFromStage() {
        Stage.RemoveEventListener(KeyboardEvent.KeyUp, OnKeyUp);
    }
    
    public static void Update(GameTime gameTime) {
        _currScreen?.Update(gameTime);
    }
    
    public static void Draw(GameTime gameTime) => _currScreen?.Draw(gameTime);

    public static void SetScreen(Screen screen) {
        RemovePrevious();
        _nextScreen = null;
        _currScreen = screen;
        _instance.AddChild(_currScreen);
    }

    public static void SetPrevious() {
        SetScreen(_prevScreen);
    }

    public static void FadeToScreen(Screen screen, Easing ease, int durationMs, Action onFinish = null) => FadeToScreen(screen, ease, durationMs, Color.Black, onFinish);

    public static void FadeToScreen(Screen screen, Easing ease, int durationMs, Color color, Action onFinish = null) {
        if (screen == _nextScreen) {
            return;
        }

        _nextScreen = screen;
        Main.OnScreenChange.Dispatch(screen is GameScreen ? ScreenType.Game : ScreenType.Menu);

        FadeScreen.Visible = true;
        FadeScreen.SetFadeColor(color);
        GTween.To(_currScreen, TweenProperty.Alpha, 0f, durationMs / 2, ease, () => {
            onFinish?.Invoke();
            SetScreen(screen);
            if (screen is GameScreen) { // its loading screen fades in by itself, anything else would let the game be seen behind it
                screen.Alpha = 1f;
                FadeScreen.Visible = false;
                return;
            }

            GTween.FromTo(screen, TweenProperty.Alpha, 0f, 1f, durationMs / 2, ease, () => FadeScreen.Visible = false);
        });
    }

    public static void FadeTo(Screen screen, Action callback = null) => FadeToScreen(screen, Easing.SineInOut, 1000, Color.Black, callback);

    public static void FadeToPrevious(Easing ease, int durationMs, Color color) {
        FadeToScreen(_prevScreen, ease, durationMs, color);
    }

    private static void RemovePrevious() {
        _prevScreen = _currScreen;
        _instance.RemoveChild(_currScreen);
    }

    private void OnKeyUp(KeyboardEvent args) {
        if ((args.Key == Key.Return && args.Alt) || Settings.FullscreenKey.Equals(args.Code)) {
            ToggleFullscreen();
        }
    }

    public static void ToggleFullscreen() {
        Settings.FullscreenState.Set(!Settings.FullscreenState);
        Main.OnFullscreenToggle.Dispatch();
    }
}

public abstract class Screen : UiContainer {
    protected Screen() {
        AddEventListener(TweenEvent.TweenStart, () => MouseChildren = false);
        AddEventListener(TweenEvent.TweenDone, () => MouseChildren = true);
    }

    public virtual void Update(GameTime gameTime) { }
    public virtual void Draw(GameTime gameTime) { }
}

public class FadeScreen : Screen {
    
    private readonly ColorRect _rect;

    public FadeScreen(Color color) {
        var config = new ColorRectConfig { X = 0, Y = 0, Width = Settings.DefaultScreenWidth, Height = Settings.DefaultScreenHeight, Color = color};
        _rect = new ColorRect(config);
        AddChild(_rect);
    }

    public void SetFadeColor(Color color) => _rect.SetColor(color);
}