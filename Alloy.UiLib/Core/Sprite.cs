using System;
using Alloy.Common;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Core;

public class Sprite : DisplayContainer {
    
    private readonly RenderData _renderData = new();

    /// <summary>
    /// Flash style vector drawing into this object's buffer. Once used the object renders as <see cref="TextureType.Vector"/>,
    /// ignoring TextureId/Extra1/Extra2.
    /// Protected like the other render internals, subclasses can make it public (see <see cref="Extra.Polygon"/>)
    /// </summary>
    public VectorGraphics Graphics => _graphics ??= new VectorGraphics(_renderData, DoBoundsUpdate);
    private VectorGraphics _graphics;

    protected TextureType TextureId;
    protected Vector4 Extra1;
    protected Vector4 Extra2;
    // also rotation

    protected Vector2 Radii {
        get;
        set {
            if (TextureId != TextureType.Ellipse) {
                throw new Exception("Sprite is not defined as Ellipse!");
            }

            field = value;
        }
    }

    private protected sealed override Bounds GetSelfBounds() => _renderData.SelfBounds;

    protected void EnsureBufferLength(int length) => _renderData.EnsureLength(length);

    protected Span<VertexUi> GetGraphicsBuffer(int length) {
        _renderData.EnsureLength(length);
        return _renderData.Buffer;
    }

    protected Span<VertexUi> GetGraphicsBuffer() => _renderData.Buffer;

    /// <summary>
    /// Only needs to be called if vertex positions change
    /// </summary>
    protected void SetGraphicsBuffer() {
        _renderData.UpdateBounds();
        DoBoundsUpdate();
    }

    internal sealed override void Draw() {
        if (!Visible) {
            return;
        }

        if (_renderData.HasData) {
            _renderData.Draw(_graphics is null
            ? CreateInstanceData(TextureId, Extra1, Extra2)
            : CreateInstanceData(TextureType.Vector, default, _graphics.InstanceExtra2)); // drawing with Graphics renders as vector
        }

        base.Draw();
    }

    /// <summary>
    /// Sets color channel 1 in all vertices in current active buffer
    /// </summary>
    protected void SetColorChannel1(Color color) => _renderData.SetColorChannel1(color);

    /// <summary>
    /// Sets color channel 2 in all vertices in current active buffer
    /// </summary>
    protected void SetColorChannel2(Color color) => _renderData.SetColorChannel2(color);
    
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

    // =========================================

    #region Dragging

    private static Sprite _dragSprite; // move to stage?
    
    public DisplayObject DropTarget { get; private set; }
    
    public void StartDrag(bool updatePosition = true) {
        if (Stage is null) { // flash lets you start a drag with an object not on stage, i'm not going to copy that behavior
            Logger.LogWarning("Aborting drag, sprite is not attached to stage!");
            return;
        }
        
        _dragSprite?.ClearDrag();
        _dragOffset = GetRelativeMousePosition();
        _dragSprite = this;
        _isDragging = true;
        _dragUpdatesPosition = updatePosition;
    }
    
    /// <param name="grabPoint"> The part of the sprite that stays under the mouse, for drags that start after the mouse moved </param>
    public void StartDrag(Vector2i grabPoint, bool updatePosition = true) {
        StartDrag(updatePosition);
        if (_isDragging) {
            _dragOffset = grabPoint;
        }
    }
    
    public void StartDrag(Box2i bounds, bool updatePosition = true) {
        StartDrag(updatePosition);
        _hasDragBounds = _isDragging;
        _dragBounds = bounds;
    }

    private void ClearDrag() {
        _isDragging = false;
        _dragOffset = Vector2i.Zero;
        _hasDragBounds = false;
        _dragSprite = null;
    }

    public void StopDrag() {
        if (_dragSprite is null || Stage is null) {
            return;
        }
        
        DropHitTest();
        ClearDrag();
    }

    private void DropHitTest() {
        DisplayObject target = null;

        var (mouse, children) = (_dragSprite.MouseEnabled, _dragSprite.MouseChildren);
        (_dragSprite.MouseEnabled, _dragSprite.MouseChildren) = (false, false); // remove self from HitTest
        
        Stage.HitTest(Stage.Mouse.GetMousePosition(), true, ref target);
        
        (_dragSprite.MouseEnabled, _dragSprite.MouseChildren) = (mouse, children);
        
        DropTarget = target;
    }

    #endregion

    #region Hitboxes
    
    private protected sealed override bool HitboxSquare(Vector2i position) => _renderData.HitboxSquare(position);

    private protected sealed override bool HitboxEllipse(Vector2i position) => RenderData.HitboxEllipse(Radii, position);

    private protected sealed override bool HitboxComplex(Vector2i position) =>
        _graphics is null ? _renderData.HitboxComplex(position) : _renderData.HitboxVector(position);
    
    #endregion

}