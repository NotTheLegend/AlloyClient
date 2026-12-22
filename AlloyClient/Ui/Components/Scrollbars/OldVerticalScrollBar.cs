using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Scrollbars;

public struct VerticalScrollBarConfig {
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public int TotalContentHeight = 0;
    public int VisibleContentHeight = 0;
    public Action<int> OnValueChanged = null;
    
    // When set, scroll value will be incremented directly from this value.
    // (e.g. when set to 32, value changes will be 32, 64, 96, etc.)
    public int ScrollStep = -1;
    
    public VerticalScrollBarConfig() { }
}

public class OldVerticalScrollBar : Sprite {
    private readonly NineSliceRect _scrollBarHandleTexture;

    private readonly Action<int> _onValueChanged;
    
    private int _dragOffset;

    private readonly int _scrollStep;
    private readonly int _scrollHeight;
    private readonly int _heightDifference;
    private int _lastScrollY;

    // Scroll input comes from whatever the bar is added to, so scrolling anywhere over the parent moves it
    private DisplayContainer _scrollSource;

    public OldVerticalScrollBar(VerticalScrollBarConfig config) {
        X = config.X;
        Y = config.Y;
        _onValueChanged = config.OnValueChanged;

        _scrollStep = config.ScrollStep == -1 ? config.Height / 20 : config.ScrollStep;

        var scrollBarTexture = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBarBg, Width = config.Width, Height = config.Height, Anchor = UiAnchor.TopMiddle, MouseEnabled = true
        });
        AddChild(scrollBarTexture);

        var handleHeight = CalculateHandleHeight(config.Height, config.TotalContentHeight, config.VisibleContentHeight);
        _scrollBarHandleTexture = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBar, CutX = 4, CutY = 4, Width = config.Width, Height = handleHeight, Anchor = UiAnchor.TopMiddle, MouseEnabled = true
        });
        AddChild(_scrollBarHandleTexture);

        _scrollHeight = config.Height - handleHeight;
        _heightDifference = config.TotalContentHeight - config.VisibleContentHeight;

        _scrollBarHandleTexture.AddEventListener(MouseEvent.LeftDown, OnHandleDown);
        //todo mousemove?
        //_scrollBarHandleTexture.AddEventListener(MouseEvent.MouseMove, OnMouseMove);
        AddEventListener(Event.Added, OnAdded);
        AddEventListener(Event.Removed, OnRemoved);

        MouseEnabled = true;
    }

    private const int MinHandleHeight = 20;

    private static int CalculateHandleHeight(int scrollBarHeight, int totalContentHeight, int visibleAreaHeight) {
        if (totalContentHeight <= visibleAreaHeight || totalContentHeight <= 0) {
            return scrollBarHeight; // nothing to scroll, handle fills the bar
        }

        var handleHeight = (int) (scrollBarHeight * (visibleAreaHeight / (float) totalContentHeight));
        // Math.Clamp throws when min > max, so a bar shorter than the min handle just uses its own height
        return Math.Min(Math.Max(handleHeight, MinHandleHeight), scrollBarHeight);
    }

    private void OnAdded() {
        _scrollSource = Parent;
        _scrollSource.AddEventListener(MouseEvent.ScrollVertical, Scroll);
    }

    private void OnRemoved() {
        _scrollSource?.RemoveEventListener(MouseEvent.ScrollVertical, Scroll);
        _scrollSource = null;
    }

    private void OnHandleDown(MouseEvent args) {
        Stage.AddEventListener(MouseEvent.LeftUp, OnHandleUp, true);
        Stage.AddEventListener(MouseEvent.MouseMove, OnMouseMove, true);
        _dragOffset = args.Coords.Y - _scrollBarHandleTexture.Y;
    }

    private void OnHandleUp(MouseEvent args) {
        args.StopImmediatePropagation();
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnHandleUp, true);
        Stage.RemoveEventListener(MouseEvent.MouseMove, OnMouseMove, true);
    }

    private void UpdateScrollHandlePosition(float newY) {
        if (_scrollHeight <= 0 || _heightDifference <= 0) { // handle fills the bar, nothing to scroll
            return;
        }

        newY = Math.Clamp(newY, 0, _scrollHeight);
        _scrollBarHandleTexture.Y = (int) newY;
        var scrollY = (int) (newY / _scrollHeight * _heightDifference);
        if (scrollY != _lastScrollY) {
            _onValueChanged(scrollY);
            _lastScrollY = scrollY;
        }
    }

    private void OnMouseMove(MouseEvent args) {
        args.StopImmediatePropagation();
        var newY = args.Coords.Y - _dragOffset;
        UpdateScrollHandlePosition(newY);
    }

    private void Scroll(MouseEvent args) {
        if (_heightDifference <= 0 || !Visible) return; // several bars can share a parent, only the shown one scrolls
        
        var newScrollY = _lastScrollY - args.VerticalDelta * _scrollStep;
        newScrollY = Math.Clamp(newScrollY, 0, _heightDifference);
    
        _onValueChanged((int) newScrollY);
    
        var handleY = newScrollY / _heightDifference * _scrollHeight;
        UpdateScrollHandlePosition(handleY);
    
        _lastScrollY = (int) newScrollY;
    }
}