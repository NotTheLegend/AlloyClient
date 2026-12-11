using System;
using Alloy.Common;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Core;

/// <summary>
/// <see cref="Shape"/> that can own children, the child API is only available to subclasses
/// </summary>
public abstract class CompositeShape : DisplayContainer {

    private readonly RenderData _renderData = new();

    protected TextureType TextureId;
    protected Vector4 Extra1;
    protected Vector4 Extra2;

    protected Vector2 Radii {
        get;
        set {
            if (TextureId != TextureType.Ellipse) {
                throw new Exception("Shape is not defined as Ellipse!");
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

    /// <summary>
    /// Sets color channel 1 in all vertices in current active buffer
    /// </summary>
    protected void SetColorChannel1(Color color) => _renderData.SetColorChannel1(color);

    /// <summary>
    /// Sets color channel 2 in all vertices in current active buffer
    /// </summary>
    protected void SetColorChannel2(Color color) => _renderData.SetColorChannel2(color);

    /// <summary>
    /// Sets color channel 3 in all vertices in current active buffer
    /// </summary>
    protected void SetColorChannel3(Color color) => _renderData.SetColorChannel3(color);

    /// <summary>
    /// Sets the per vertex Extra in all vertices in current active buffer
    /// </summary>
    protected void SetVertexExtra(Vector4 extra) => _renderData.SetExtra(extra);

    internal sealed override void Draw() {
        if (!Visible) {
            return;
        }

        if (_renderData.HasData) {
            _renderData.Draw(CreateInstanceData(TextureId, Extra1, Extra2));
        }

        base.Draw();
    }

    #region Hitboxes

    private protected sealed override bool HitboxSquare(Vector2i position) => _renderData.HitboxSquare(position);

    private protected sealed override bool HitboxEllipse(Vector2i position) => RenderData.HitboxEllipse(Radii, position);

    private protected sealed override bool HitboxComplex(Vector2i position) => _renderData.HitboxComplex(position);

    #endregion
}
