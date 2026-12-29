using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

/// <summary> Can't be clicked right after something changes, so nobody accepts something they haven't seen </summary>
public sealed class TradeButton : Sprite {

    private const double WaitTime = 3200; // a bit more than the server's
    private const int Cut = 5;

    private readonly CutEdgeRect _background;
    private readonly CutEdgeRect _bar;
    private readonly SimpleText _label;
    private readonly int _width;
    private readonly int _height;

    private double _resetAt;
    private bool _isCounting;
    private bool _isOver;

    public TradeButton(int width, int height) {
        _width = width;
        _height = height;
        MouseChildren = false;
        TabEnabled = true;
        _background = AddChild(new CutEdgeRect(new CutEdgeConfig { Width = width, Height = height, CutX = Cut, CutY = Cut }));
        _bar = AddChild(new CutEdgeRect(new CutEdgeConfig { Width = Cut * 2, Height = height, CutX = Cut, CutY = Cut, Color = Color.RGB(0xBFBFBF) }));
        _label = AddChild(new SimpleText(new TextConfig {
            Text = "Trade", Y = height * 2 / 9, FontSize = 19, FontType = FontType.Bold, Color = Color.RGB(0x363636), MaxWidth = width, Layout = new TextLayout(TextAlign.Center)
        }));

        AddEventListener(MouseEvent.MouseOver, () => SetOver(true));
        AddEventListener(MouseEvent.MouseOut, () => SetOver(false));
        AddEventListener(Event.AddedToStage, () => AddEventListener(Event.EnterFrame, OnEnterFrame));
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, OnEnterFrame));
        Reset();
    }

    /// <summary> Starts the countdown again </summary>
    public void Reset() {
        _isCounting = true;
        _resetAt = Main.GameTime.TotalMs;
        SetState(false, "Trade");
    }

    /// <summary> Until the next reset </summary>
    public void Disable(string text = "Trade") {
        _isCounting = false;
        SetState(false, text);
    }

    private void SetState(bool enabled, string text) {
        MouseEnabled = enabled;
        _bar.Visible = false; // shown again by the countdown
        _label.SetText(text);
        UpdateColor();
    }

    private void OnEnterFrame() {
        if (!_isCounting) {
            return;
        }

        var progress = (Main.GameTime.TotalMs - _resetAt) / WaitTime;
        if (progress >= 1) {
            _isCounting = false;
            SetState(true, "Trade");
            return;
        }

        var width = (int)(_width * progress);
        _bar.Visible = width > Cut * 2;
        if (_bar.Visible) {
            _bar.Resize(width, _height);
        }
    }

    private void SetOver(bool over) {
        _isOver = over;
        UpdateColor();
    }

    private void UpdateColor() => _background.SetColor(Color.RGB(!MouseEnabled ? 0x7F7F7F : _isOver ? 0xFFDC85 : 0xFFFFFFu));
}
