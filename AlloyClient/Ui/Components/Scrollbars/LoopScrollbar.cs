using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;

namespace AlloyClient.Ui.Components.Scrollbars;

public sealed class LoopScrollbar : Container {

    public readonly NineSliceRect Track;
    public readonly Container Handle = new();

    public readonly float SlotWidth;
    
    public int MouseSlot => Math.Clamp((int)(GetRelativeMousePosition().X / SlotWidth), 0, _slots - 1);

    private readonly int _slots;

    public LoopScrollbar(int width, int height, int slots) {
        _slots = slots;
        SlotWidth = (float)width / slots;
        Scissor = new ScissorRect(0, 0, width, height);

        Track = AddChild(CreateBar(0, width, height));
        Track.SetColor(Color.Black);

        AddChild(Handle);
        AddHandle(0, height);
        AddHandle(-width, height);
    }
    
    public void SetPosition(float position) => Handle.X = (int)((position % _slots + _slots) % _slots * SlotWidth);

    private void AddHandle(int x, int height) {
        var bar = Handle.AddChild(CreateBar(x, (int)SlotWidth, height));
        bar.AddEventListener(MouseEvent.MouseOver, () => bar.ColorTransformation = Transforms.WhiteHover);
        bar.AddEventListener(MouseEvent.MouseOut, () => bar.ColorTransformation = Transforms.Default);
    }

    private static NineSliceRect CreateBar(int x, int width, int height) => new(new NineSliceConfig {
        SliceData = SliceLibrary.ScrollBar, CutX = 4, CutY = 4, X = x, Width = width, Height = height, MouseEnabled = true
    });
}