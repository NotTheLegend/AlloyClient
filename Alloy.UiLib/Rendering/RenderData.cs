using System;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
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

    /// <summary>
    /// Set by <see cref="UpdateBounds"/>, or by <see cref="VectorGraphics"/> which measures its own drawing
    /// </summary>
    public Bounds SelfBounds { get; set; } = Bounds.Zero;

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

    /// <summary>
    /// Hit test for <see cref="VectorGraphics"/> drawing. Its triangles also cover the glow and the outside of curves, so this
    /// checks which side of the edge the position is on, with the same values RenderVector in Ui.frag uses
    /// </summary>
    public bool HitboxVector(Vector2i position) {
        var point = new Vector2(position.X, position.Y);
        for (var i = 0; i < _vertexCount; i += 3) {
            ref readonly var a = ref _vertexData[i + 0];
            ref readonly var b = ref _vertexData[i + 1];
            ref readonly var c = ref _vertexData[i + 2];

            var ab = b.Position - a.Position;
            var ac = c.Position - a.Position;
            var ap = point - a.Position;
            var area = ab.X * ac.Y - ab.Y * ac.X;
            if (area == 0f) {
                continue;
            }

            // Barycentric weights
            var wb = (ap.X * ac.Y - ap.Y * ac.X) / area;
            var wc = (ab.X * ap.Y - ab.Y * ap.X) / area;
            var wa = 1f - wb - wc;
            const float seam = -1e-4f; // a point right between two triangles shouldn't miss both
            if (wa < seam || wb < seam || wc < seam) {
                continue;
            }

            var mode = a.Extra.Y; // same for the whole triangle
            float inside;
            if (mode == 0f) {
                inside = wa * a.Extra.X + wb * b.Extra.X + wc * c.Extra.X; // distance to a straight edge
            } else {
                var uv = wa * a.Uv + wb * b.Uv + wc * c.Uv;
                inside = -mode * (uv.X * uv.X - uv.Y); // side of the curve
            }

            if (inside >= 0f) {
                return true;
            }
        }

        return false;
    }

    #endregion
}
