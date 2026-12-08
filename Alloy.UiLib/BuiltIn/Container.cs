using Alloy.UiLib.Core;

namespace Alloy.UiLib.BuiltIn;

public struct ContainerConfig {
    public int X = 0;
    public int Y = 0;
    public UiAnchor Anchor = UiAnchor.None;

    public ContainerConfig() { }
}

public class Container : DisplayContainer {
    public Container() : this(new ContainerConfig{Anchor = UiAnchor.None}) { }
    
    public Container(ContainerConfig config) {
        X = config.X;
        Y = config.Y;
        Anchor = config.Anchor;
    }

    public new bool MouseChildren { get => base.MouseChildren; set => base.MouseChildren = value; }

    #region Children

    public new int NumChildren => base.NumChildren;

    public new T AddChild<T>(T child) where T : DisplayObject => base.AddChild(child);

    public new T AddChildAt<T>(T child, int index) where T : DisplayObject => base.AddChildAt(child, index);

    public new bool Contains(DisplayObject child) => base.Contains(child);

    public new DisplayObject GetChildAt(int index) => base.GetChildAt(index);

    public new int GetChildIndex(DisplayObject child) => base.GetChildIndex(child);

    public new T RemoveChild<T>(T child) where T : DisplayObject => base.RemoveChild(child);

    public new DisplayObject RemoveChildAt(int index) => base.RemoveChildAt(index);

    public new void RemoveChildren(int start = 0, int end = int.MaxValue) => base.RemoveChildren(start, end);

    public new void SetChildIndex(DisplayObject child, int index) => base.SetChildIndex(child, index);

    public new void SwapChildren(DisplayObject child1, DisplayObject child2) => base.SwapChildren(child1, child2);

    public new void SwapChildrenAt(int index1, int index2) => base.SwapChildrenAt(index1, index2);

    #endregion
}
