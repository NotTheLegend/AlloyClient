using System;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Rendering;

/// <summary>
/// Vertex buffer, self bounds and hitbox logic shared by <see cref="Shape"/> and <see cref="Sprite"/>
/// </summary>
internal sealed class RenderData {

    private VertexUi[] _vertexData = [];
    private int _vertexCount;

    public bool HasData => _vertexCount > 0;

    public Bounds SelfBounds { get; private set; } = Bounds.Zero;

    public Span<VertexUi> Buffer => _vertexData.AsSpan(0, _vertexCount);

    public void EnsureLength(int length) {
        if (length % 3 != 0 || length < 0) {
            throw new Exception($"Length needs to be a multiple of 3 and greater than 0, actual: {length}, remainder: {length % 3}");
        }

        _vertexCount = length;

        if (_vertexData.Length < length) {
            var oldLength = _vertexData.Length;
            Array.Resize(ref _vertexData, length);

            // Array.Resize zeroes new slots, run the constructor so they get VertexUi's defaults (white C1)
            _vertexData.AsSpan(oldLength).Fill(new VertexUi());
        }
    }

    public void UpdateBounds() {
        if (!HasData) {
            SelfBounds = Bounds.Zero;
            return;
        }

        var x = 0f;
        var y = 0f;
        var x1 = 0f;
        var y1 = 0f;

        foreach (ref var vertex in Buffer) {
            x = Math.Min(x, vertex.Position.X);
            y = Math.Min(y, vertex.Position.Y);
            x1 = Math.Max(x1, vertex.Position.X);
            y1 = Math.Max(y1, vertex.Position.Y);
        }

        SelfBounds = new Bounds((int)x, (int)y, (int)x1, (int)y1);
    }

    public void SetColorChannel1(Color color) {
        foreach (ref var data in Buffer) {
            data.ColorChannel1 = color;
        }
    }

    public void SetColorChannel2(Color color) {
        foreach (ref var data in Buffer) {
            data.ColorChannel2 = color;
        }
    }

    public void SetColorChannel3(Color color) {
        foreach (ref var data in Buffer) {
            data.ColorChannel3 = color;
        }
    }

    public void SetExtra(Vector4 extra) {
        foreach (ref var data in Buffer) {
            data.Extra = extra;
        }
    }

    public void Draw(in SpriteInstanceData instance) {
        SpriteRender.Draw(instance, Buffer);
    }

    #region Hitboxes

    public bool HitboxSquare(Vector2i position) => SelfBounds.Contains(position);

    public static bool HitboxEllipse(Vector2 radii, Vector2i position) {
        var (rx, ry) = radii;
        var (x, y) = position;
        return (x - rx) * (x - rx) / (rx * rx) + (y - ry) * (y - ry) / (ry * ry) <= 1;
    }

    public bool HitboxComplex(Vector2i position) {
        for (var i = 0; i < _vertexCount; i += 3) {
            var t1 = _vertexData[i + 0].Position;
            var t2 = _vertexData[i + 1].Position;
            var t3 = _vertexData[i + 2].Position;

            var d1 = (position.X - t2.X) * (t1.Y - t2.Y) - (t1.X - t2.X) * (position.Y - t2.Y);
            var d2 = (position.X - t3.X) * (t2.Y - t3.Y) - (t2.X - t3.X) * (position.Y - t3.Y);
            var d3 = (position.X - t1.X) * (t3.Y - t1.Y) - (t3.X - t1.X) * (position.Y - t1.Y);

            if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) {
                return true;
            }
        }

        return false;
    }

    #endregion
}
