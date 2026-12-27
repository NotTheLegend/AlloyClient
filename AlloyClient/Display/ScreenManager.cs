using System.Collections.Generic;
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

    private static readonly Dictionary<Type, Vector2i> FocusPositions = []; // of the button that was used to leave each screen
    private static Vector2i _returnPosition;
    private static bool _isReturning;
    private static bool _needsFocus;

    public static bool IsInGame => _currScreen is GameScreen;

    public ScreenManager() {
        _instance = this;
        FadeScreen.Visible = false;
        _instance.AddChild(FadeScreen);
    }

    protected override void OnAddedToStage() {
        Stage.AddEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        Stage.AddEventListener(Event.Cancel, OnCancel);
        Stage.AddEventListener(ControllerEvent.ButtonDown, OnControllerDown);
    }

    protected override void OnRemovedFromStage() {
        Stage.RemoveEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        Stage.RemoveEventListener(Event.Cancel, OnCancel);
        Stage.RemoveEventListener(ControllerEvent.ButtonDown, OnControllerDown);
    }
    
    public static void Update(GameTime gameTime) {
        if (_needsFocus) {
            _needsFocus = false;
            RestoreFocus();
        }

        _currScreen?.Update(gameTime);
    }
    
    public static void Draw(GameTime gameTime) => _currScreen?.Draw(gameTime);

    public static void SetScreen(Screen screen) {
        SaveFocus(screen);
        RemovePrevious();
        _currScreen = screen;
        _instance.AddChild(_currScreen);
        _needsFocus = true;
    }

    private static void SaveFocus(Screen next) {
        var stage = _instance.Stage;
        _isReturning = FocusPositions.Remove(next.GetType(), out _returnPosition);
        if (next is GameScreen) {
            FocusPositions.Clear(); // it's a new start after a game
        } else if (!_isReturning && stage.IsFocusVisible && _currScreen.Contains(stage.Focus)) {
            var bounds = stage.Focus.GetBounds(null);
            FocusPositions[_currScreen.GetType()] = (bounds.Min + bounds.Max) / 2;
        }
    }

    // The mouse doesn't need one
    private static void RestoreFocus() {
        var stage = _instance.Stage;
        if (!stage.IsFocusUsed || stage.Modal != null || _currScreen.MainTarget == null) {
            return;
        }

        if (!_isReturning || !stage.ShowFocusAt(_currScreen, _returnPosition)) {
            stage.ShowFocus(_currScreen.MainTarget);
        }
    }

    public static void SetPrevious() {
        SetScreen(_prevScreen);
    }

    public static void FadeToScreen(Screen screen, Easing ease, int durationMs, Action onFinish = null) => FadeToScreen(screen, ease, durationMs, Color.Black, onFinish);

    public static void FadeToScreen(Screen screen, Easing ease, int durationMs, Color color, Action onFinish = null) {
        Main.OnScreenChange.Dispatch(screen is GameScreen ? ScreenType.Game : ScreenType.Menu);

        FadeScreen.Visible = true;
        FadeScreen.SetFadeColor(color);
        screen.Alpha = 0f;
        GTween.Add(Tween.New(_currScreen, ease, durationMs / 2, 0f, EaseType.Alpha, 0, () => { onFinish?.Invoke(); SetScreen(screen); }));
        GTween.Add(Tween.New(screen, ease, durationMs / 2, 1f, EaseType.Alpha, durationMs / 2, () => { FadeScreen.Visible = false; }));
    }

    public static void FadeTo(Screen screen, Action callback = null) => FadeToScreen(screen, Easing.SineInOut, 1000, Color.Black, callback);

    public static void FadeToPrevious(Easing ease, int durationMs, Color color) {
        FadeToScreen(_prevScreen, ease, durationMs, color);
    }

    private static void RemovePrevious() {
        _prevScreen = _currScreen;
        _instance.RemoveChild(_currScreen);
    }

    private static void OnCancel() {
        if (!FadeScreen.Visible) { // already on the way to another one
            _currScreen.OnCancel();
        }
    }

    private static void OnControllerDown(ControllerEvent args) {
        if (FadeScreen.Visible) {
            args.StopPropagation();
        }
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
    public virtual DisplayObject MainTarget => null; // where a controller starts, nothing has the focus without it

    public virtual void Update(GameTime gameTime) { }
    public virtual void Draw(GameTime gameTime) { }
    public virtual void OnCancel() { } // the back button of a controller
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