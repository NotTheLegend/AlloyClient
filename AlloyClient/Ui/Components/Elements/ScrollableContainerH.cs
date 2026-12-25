using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;
using AlloyClient.Ui.Components.Scrollbars;

namespace AlloyClient.Ui.Components.Elements;

public class ScrollableContainerH : UiContainer {

    private const int FocusMargin = 12;

    public readonly Container Content;

    public int ViewWidth { get; private set; }
    public int ViewHeight { get; private set; }

    private readonly HorizontalScrollbar _scrollbar;
    private readonly int _padding;
    private readonly int _scrollbarWidth;
    private readonly int _scrollbarMargin;
    private int _contentWidth;

    private int TotalWidth => _contentWidth + _padding * 2;
    private int ScrollRange => Math.Max(0, TotalWidth - ViewWidth);
    
    public ScrollableContainerH(ScrollableContainerConfig config, bool verticalScroll = false) {
        X = config.X;
        Y = config.Y;
        _padding = config.Padding;
        _scrollbarWidth = config.ScrollbarWidth;
        _scrollbarMargin = config.ScrollbarMargin;
        HitboxType = CollisionType.Custom;

        Content = new Container(new ContainerConfig { X = _padding });
        Content.AddEventListener(FocusEvent.FocusIn, OnFocusIn);
        AddChild(Content);

        _scrollbar = new HorizontalScrollbar(config.Width, _scrollbarWidth, verticalScroll);
        _scrollbar.X = _scrollbarMargin;
        _scrollbar.AddEventListener(Event.Changed, OnScroll);
        AddChild(_scrollbar);

        Resize(config.Width, config.Height);
    }

    protected override bool CustomHitbox(Vector2i pos) => true;

    protected override void OnAddedToStage() => AddEventListener(Event.EnterFrame, CheckContentWidth);

    protected override void OnRemovedFromStage() => RemoveEventListener(Event.EnterFrame, CheckContentWidth);

    public void Resize(int width, int height) {
        ViewWidth = width;
        ViewHeight = height;
        Scissor = new ScissorRect(0, 0, width, height);

        var x = Content.X;
        _scrollbar.Resize(width - _scrollbarMargin * 2, _scrollbarWidth);
        _scrollbar.Y = height - _scrollbarMargin - _scrollbarWidth;
        UpdateScrollbar(x);
    }

    public void SetPosition(float position) {
        CheckContentWidth();
        _scrollbar.SetPosition(position);
    }

    private void CheckContentWidth() {
        if (Content.Width != _contentWidth) {
            UpdateScrollbar(Content.X);
        }
    }

    private void UpdateScrollbar(int contentX) {
        _contentWidth = Content.Width;
        var range = ScrollRange;
        contentX = Math.Clamp(contentX, _padding - range, _padding);

        _scrollbar.Visible = range > 0;
        _scrollbar.SetIndicatorSize(ViewWidth, TotalWidth, false);
        _scrollbar.SetPosition(range > 0 ? (_padding - contentX) / (float)range : 0);
        Content.X = contentX;
    }

    private void OnFocusIn(FocusEvent args) {
        if (!Stage.IsFocusVisible) {
            return;
        }

        var bounds = ((DisplayObject)args.Target).GetBounds(Content);
        var x = Math.Min(Content.X, ViewWidth - FocusMargin - bounds.Max.X);
        UpdateScrollbar(Math.Max(x, FocusMargin - bounds.Min.X));
    }

    private void OnScroll() => Content.X = (int)(_padding - ScrollRange * _scrollbar.Position);
}