using System;
using Alloy.Common;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Core;

public class Shape : DisplayObject {

    private readonly RenderData _renderData = new();

    /// <summary>
    /// Flash style vector drawing into this object's buffer. Once used the object renders as <see cref="TextureType.Vector"/>,
    /// ignoring TextureId/Extra1/Extra2.
    /// Protected like the other render internals, subclasses can make it public (see <see cref="Extra.Polygon"/>)
    /// </summary>
    protected VectorGraphics Graphics => _graphics ??= new VectorGraphics(_renderData, DoBoundsUpdate);
    private VectorGraphics _graphics;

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
        if (!Visible || !_renderData.HasData) {
            return;
        }

        _renderData.Draw(_graphics is null
            ? CreateInstanceData(TextureId, Extra1, Extra2)
            : CreateInstanceData(TextureType.Vector, default, _graphics.InstanceExtra2)); // drawing with Graphics renders as vector
    }

    #region Hitboxes

    private protected sealed override bool HitboxSquare(Vector2i position) => _renderData.HitboxSquare(position);

    private protected sealed override bool HitboxEllipse(Vector2i position) => RenderData.HitboxEllipse(Radii, position);

    private protected sealed override bool HitboxComplex(Vector2i position) =>
        _graphics is null ? _renderData.HitboxComplex(position) : _renderData.HitboxVector(position);

    #endregion
}
