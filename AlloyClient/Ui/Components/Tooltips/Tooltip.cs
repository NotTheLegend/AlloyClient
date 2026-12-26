using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Tooltips;

public abstract class Tooltip : UiElement {

    private NineSliceRect TooltipSprite;
    private NineSliceConfig TooltipConfig;


    private Container Contain;

    public DisplayObject Target; // shown beside it instead of at the mouse

    public int ToolWidth;
    public int ToolHeight;
    
    protected Tooltip(int width, int height) {
        ClampToStage = true;
        MouseEnabled = false;
        MouseChildren = false;

        ToolWidth = width;
        ToolHeight = height;

        Contain = new Container();
        AddChild(Contain);
    }

    public virtual void DrawSprite()
    {
        TooltipConfig = new NineSliceConfig
        {
            SliceData = SliceLibrary.TooltipBackgroundSmall,
            CutX = 5,
            CutY = 5,
            Width = ToolWidth,
            Height = ToolHeight
        };
        TooltipSprite = new NineSliceRect(TooltipConfig);
        Contain.AddChild(TooltipSprite);
    }

    protected override void OnAddedToStage() {
        AddEventListener(Event.EnterFrame, OnEnterFrame);
    }

    protected override void OnRemovedFromStage() {
        RemoveEventListener(Event.EnterFrame, OnEnterFrame);
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
    }

    private void OnEnterFrame() {
        var mouse = Stage.Mouse.GetMousePosition();
        var area = Target == null ? new Box2i(mouse, mouse) : Target.GetBounds(null);
        var center = (area.Min + area.Max) / 2;
        var isLeft = center.X < Stage.StageWidth / 2;
        var isTop = center.Y < Stage.StageHeight / 2;

        X = isLeft ? area.Max.X : area.Min.X;
        Y = isTop ? area.Min.Y : area.Max.Y;
        Anchor = AnchorFromQuadrants(isLeft, isTop);
    }

    private static UiAnchor AnchorFromQuadrants(bool x, bool y) => (x, y) switch {
        (true, true) => UiAnchor.TopLeft,
        (false, true) => UiAnchor.TopRight,
        (true, false) => UiAnchor.BottomLeft,
        (false, false) => UiAnchor.BottomRight,
    };
}