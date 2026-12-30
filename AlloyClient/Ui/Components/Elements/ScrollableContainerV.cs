using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;
using AlloyClient.Ui.Components.Scrollbars;

namespace AlloyClient.Ui.Components.Elements;

public struct ScrollableContainerConfig {
    public int X = 0;
    public int Y = 0;
    public int Width = 0;
    public int Height = 0;
    public int Padding = 0;
    public int ScrollbarWidth = 10;
    public int ScrollbarMargin = 4;

    public ScrollableContainerConfig() { }
}

public class ScrollableContainerV : UiContainer {

    private const int FocusMargin = 12;

    public readonly Container Content;

    public int ViewWidth { get; private set; }
    public int ViewHeight { get; private set; }

    private readonly VerticalScrollbar _scrollbar;
    private readonly int _padding;
    private readonly int _scrollbarWidth;
    private readonly int _scrollbarMargin;
    private int _contentHeight;

    private int TotalHeight => _contentHeight + _padding * 2;
    private int ScrollRange => Math.Max(0, TotalHeight - ViewHeight);
    
    public ScrollableContainerV(ScrollableContainerConfig config, bool horizontalScroll = false) {
        X = config.X;
        Y = config.Y;
        _padding = config.Padding;
        _scrollbarWidth = config.ScrollbarWidth;
        _scrollbarMargin = config.ScrollbarMargin;
        HitboxType = CollisionType.Custom;

        Content = new Container(new ContainerConfig { Y = _padding });
        Content.AddEventListener(FocusEvent.FocusIn, OnFocusIn);
        AddChild(Content);

        _scrollbar = new VerticalScrollbar(_scrollbarWidth, config.Height, horizontalScroll);
        _scrollbar.Anchor = UiAnchor.TopRight;
        _scrollbar.Y = _scrollbarMargin;
        _scrollbar.AddEventListener(Event.Changed, OnScroll);
        AddChild(_scrollbar);

        Resize(config.Width, config.Height);
    }
    
    protected override bool CustomHitbox(Vector2i pos) => true;

    protected override void OnAddedToStage() => AddEventListener(Event.EnterFrame, CheckContentHeight);

    protected override void OnRemovedFromStage() => RemoveEventListener(Event.EnterFrame, CheckContentHeight);

    public void Resize(int width, int height) {
        ViewWidth = width;
        ViewHeight = height;
        Scissor = new ScissorRect(0, 0, width, height);

        var y = Content.Y;
        _scrollbar.Resize(_scrollbarWidth, height - _scrollbarMargin * 2);
        _scrollbar.X = width - _scrollbarMargin;
        UpdateScrollbar(y);
    }
    
    public void SetPosition(float position) {
        CheckContentHeight();
        _scrollbar.SetPosition(position);
    }

    private void CheckContentHeight() {
        if (Content.Height != _contentHeight) {
            UpdateScrollbar(Content.Y);
        }
    }
    
    private void UpdateScrollbar(int contentY) {
        _contentHeight = Content.Height;
        var range = ScrollRange;
        contentY = Math.Clamp(contentY, _padding - range, _padding);

        _scrollbar.Visible = range > 0;
        _scrollbar.SetIndicatorSize(ViewHeight, TotalHeight, false);
        _scrollbar.SetPosition(range > 0 ? (_padding - contentY) / (float)range : 0);
        Content.Y = contentY;
    }

    private void OnFocusIn(FocusEvent args) {
        if (!Stage.IsFocusVisible) {
            return;
        }

        var bounds = ((DisplayObject)args.Target).GetBounds(Content);
        ScrollTo(bounds.Min.Y, bounds.Max.Y);
    }

    /// <summary> Only as far as it's needed for this part of the content to be visible </summary>
    public void ScrollTo(int top, int bottom) {
        var y = Math.Min(Content.Y, ViewHeight - FocusMargin - bottom);
        UpdateScrollbar(Math.Max(y, FocusMargin - top));
    }

    private void OnScroll() => Content.Y = (int)(_padding - ScrollRange * _scrollbar.Position);
}