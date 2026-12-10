using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.UiLib.Rendering;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Extra;

/// <summary>
/// Flash style vector drawing (beginFill, moveTo, lineTo, curveTo, drawRect...) into a Shape/Sprite's vertex buffer.
/// Fills render with <see cref="Core.TextureType.Vector"/>: anti-aliased edges plus an optional outline and glow,
/// all from the per pixel distance to the shape's edge. Compared to Flash, everything is single pass triangles:
/// <list type="bullet">
/// <item>Each fill sub path is fanned from a centre point, so it must be star shaped (some point sees all of it, any convex shape does), no holes or self intersections</item>
/// <item>Curves are exact per pixel (quadratic, Loop-Blinn) without outline/glow, a curve dipping in needs its control point visible from the centre too.
/// With an outline or glow set, curves are built as short straight edges so the bands follow them exactly</item>
/// <item>Outline/glow bands are exact (mitered at corners), except in features thinner than about twice the outline width</item>
/// <item>Outline width and glow are per object (like a Flash filter), set them before or after drawing. Outline colour can be set per fill, outline and glow colours per edge</item>
/// <item>Lines are one quad per segment with butt ends and no anti-aliasing, translucent lines double blend where segments meet</item>
/// <item>No gradients yet, circles/ellipses are 8 quadratic curves</item>
/// </list>
/// </summary>
public sealed class Graphics {

    private static readonly ILogger Logger = UiRender.LogFactory.CreateLogger(nameof(Graphics));

    private const float InsideDistance = 1e5f; // renders as solid fill, far "inside" any outline band
    private const float MiterLimit = 4f; // max corner offset in glow widths, stops sharp corners spiking
    private const float BandMargin = 1.5f; // px past the outline the edge bands reach, room for its inner anti-aliasing
    private const float MaxInwardSpeed = 8f; // band corner speed limit (1 = edge speed), sharp corners move fast along their bisector
    private const float CurveSegmentLength = 6f; // px per segment when a curve is drawn as lines
    private const float SamePointEpsilonSq = 1e-6f; // points closer than this are one point, float paths rarely land exactly

    // Vertex Extra.y, must match Ui.frag RenderVector
    private const float CurveNone = 0f; // Extra.x is the distance, used for anything rendered as plain fill
    private const float CurveConvex = 1f;  // bulges away from the centre, keeps the chord side of the curve
    private const float CurveConcave = -1f; // dips towards the centre, keeps the control point side

    private enum ItemKind : byte { Fill, Line }

    /// <param name="OutlineColor">Fill's own outline colour, null = the object's <see cref="SetOutline"/> colour</param>
    private readonly record struct DrawItem(ItemKind Kind, int Start, int Count, Color Color, Color? OutlineColor, Vector2 From, Vector2 To, float Thickness);

    /// <summary>
    /// Path edge from point i to i + 1, straight or a quadratic curve through <see cref="Control"/>.
    /// Outline/Glow are its own colours from <see cref="EdgeStyle(Color?, Color?)"/>, null = the fill's/object's
    /// </summary>
    private readonly record struct Edge(bool Curved, Vector2 Control, Color? Outline, Color? Glow);

    /// <summary>
    /// Part of an edge's band: the quad its wavefront swept between two events, A/B on the edge side, D/C deeper in
    /// </summary>
    private readonly record struct BandQuad(int Edge, Vector2 A, Vector2 B, Vector2 C, Vector2 D);

    private readonly RenderData _renderData;
    private readonly Action _onChanged;

    // What has been drawn, rebuilt into vertices on every commit so outline/glow changes apply to existing fills
    private readonly List<DrawItem> _items = [];
    private readonly List<Vector2> _fillPoints = [];
    private readonly List<Edge> _fillEdges = [];
    private readonly List<DrawItem> _pendingLines = []; // lines drawn during a fill go on top of it, so they wait for EndFill
    private readonly List<VertexUi> _vertices = [];

    private readonly List<Vector2> _path = [];
    private readonly List<Edge> _pathEdges = [];
    private readonly List<Vector2> _offsets = [];
    private readonly List<Vector2> _normals = [];
    private readonly List<int> _waveEdges = [];
    private readonly List<Vector2> _wavePoints = [];
    private readonly List<Vector2> _waveVelocities = [];
    private readonly List<BandQuad> _bandQuads = [];
    private readonly List<Vector2> _flatPoints = [];
    private readonly List<Edge> _flatEdges = [];
    private readonly List<Vector2> _kernel = [];
    private readonly List<Vector2> _clipScratch = [];
    private float _clipSign = 1f; // outward normal sign of the fill being built

    private bool _filling;
    private Color _fillColor;
    private Color? _fillOutlineColor;
    private Color? _edgeOutlineColor;
    private Color? _edgeGlowColor;
    private Color _buildOutlineColor; // colours of the edge being built
    private Color _buildGlowColor;

    private float _lineThickness = -1f; // < 0 = no line, like Flash's lineStyle() with no args
    private Color _lineColor;

    private float _outlineWidth;
    private Color _outlineColor;
    private float _glowWidth;
    private Color _glowColor;

    private Vector2 _pen;

    internal Graphics(RenderData renderData, Action onChanged) {
        _renderData = renderData;
        _onChanged = onChanged;
    }

    /// <summary>
    /// (outline width, glow width), passed as the instance's Extra2
    /// </summary>
    internal Vector4 InstanceExtra2 => new(_outlineWidth, _glowWidth, 0f, 0f);

    #region Style

    public void BeginFill(uint rgb, float alpha = 1f) => BeginFill(Color.RGB(rgb, alpha));

    /// <summary>
    /// Fill with its own outline colour instead of the object's <see cref="SetOutline"/> colour, the width still comes from SetOutline.
    /// Not part of Flash's api
    /// </summary>
    public void BeginFill(uint rgb, float alpha, uint outlineRgb, float outlineAlpha = 1f) =>
        BeginFill(Color.RGB(rgb, alpha), Color.RGB(outlineRgb, outlineAlpha));

    public void BeginFill(Color color) => BeginFill(color, null);

    public void BeginFill(Color color, Color? outlineColor) {
        if (_filling) {
            EndFill(); // Flash closes the previous fill
        }

        _filling = true;
        _fillColor = color;
        _fillOutlineColor = outlineColor;
        _edgeOutlineColor = null;
        _edgeGlowColor = null;
        StartPath();
    }

    /// <summary>
    /// Outline and glow colours for the fill edges drawn after this (LineTo/CurveTo and the closing edge), like changing Flash's
    /// lineStyle between lineTo calls. Null keeps the fill's/object's colour. Widths still come from SetOutline/SetGlow,
    /// BeginFill resets it. Not part of Flash's api
    /// </summary>
    public void EdgeStyle(Color? outlineColor, Color? glowColor) {
        _edgeOutlineColor = outlineColor;
        _edgeGlowColor = glowColor;
    }

    public void EdgeStyle(uint outlineRgb, uint glowRgb, float outlineAlpha = 1f, float glowAlpha = 1f) =>
        EdgeStyle(Color.RGB(outlineRgb, outlineAlpha), Color.RGB(glowRgb, glowAlpha));

    public void EndFill() {
        if (!_filling) {
            return;
        }

        CloseSubPath();
        _filling = false;

        _items.AddRange(_pendingLines);
        _pendingLines.Clear();
        Commit();
    }

    /// <summary>
    /// Thickness in pixels, a negative thickness turns lines off
    /// </summary>
    public void LineStyle(float thickness = -1f, uint rgb = 0, float alpha = 1f) {
        _lineThickness = thickness;
        _lineColor = Color.RGB(rgb, alpha);
    }

    /// <summary>
    /// Band of <paramref name="width"/> px just inside every fill's edge. Applies to the whole object, 0 width removes it
    /// </summary>
    public void SetOutline(float width, uint rgb = 0, float alpha = 1f) {
        _outlineWidth = MathF.Max(width, 0f);
        _outlineColor = Color.RGB(rgb, alpha);
        Commit();
    }

    /// <summary>
    /// Glow fading out over <paramref name="width"/> px outside every fill's edge, fills grow by the width to make room for it.
    /// Applies to the whole object, 0 width removes it
    /// </summary>
    public void SetGlow(float width, uint rgb = 0, float alpha = 1f) {
        _glowWidth = MathF.Max(width, 0f);
        _glowColor = Color.RGB(rgb, alpha);
        Commit();
    }

    public void Clear() {
        _items.Clear();
        _fillPoints.Clear();
        _fillEdges.Clear();
        _pendingLines.Clear();
        _filling = false;
        _lineThickness = -1f;
        _pen = Vector2.Zero;
        StartPath();
        Commit();
    }

    #endregion

    #region Path

    public void MoveTo(float x, float y) {
        if (_filling) {
            CloseSubPath(); // each MoveTo starts a new sub path of the same fill
        }

        _pen = new Vector2(x, y);
        StartPath();
    }

    public void LineTo(float x, float y) {
        var to = new Vector2(x, y);

        AddLine(_pen, to);

        if (_filling && (to - _path[^1]).LengthSquared > SamePointEpsilonSq) {
            _pathEdges.Add(new Edge(false, default, _edgeOutlineColor, _edgeGlowColor));
            _path.Add(to);
        }

        _pen = to;

        if (!_filling) {
            Commit();
        }
    }

    /// <summary>
    /// Quadratic curve from the pen to the anchor, pulled towards the control point, like Flash's curveTo
    /// </summary>
    public void CurveTo(float controlX, float controlY, float anchorX, float anchorY) {
        var from = _pen;
        var control = new Vector2(controlX, controlY);
        var to = new Vector2(anchorX, anchorY);

        // Lines have no curve rendering, they follow the curve in short segments
        if (_lineThickness > 0f) {
            var length = (control - from).Length + (to - control).Length;
            var segments = Math.Clamp((int)MathF.Ceiling(length / CurveSegmentLength), 2, 64);
            var last = from;
            for (var i = 1; i <= segments; i++) {
                var t = (float)i / segments;
                var u = 1f - t;
                var point = u * u * from + 2f * u * t * control + t * t * to;
                AddLine(last, point);
                last = point;
            }
        }

        if (_filling) {
            _pathEdges.Add(new Edge(true, control, _edgeOutlineColor, _edgeGlowColor));
            _path.Add(to);
        }

        _pen = to;

        if (!_filling) {
            Commit();
        }
    }

    private void StartPath() {
        _path.Clear();
        _pathEdges.Clear();
        _path.Add(_pen);
    }

    private void AddLine(Vector2 from, Vector2 to) {
        if (_lineThickness <= 0f || from == to) {
            return;
        }

        var line = new DrawItem(ItemKind.Line, 0, 0, _lineColor, null, from, to, _lineThickness);
        if (_filling) {
            _pendingLines.Add(line);
        } else {
            _items.Add(line);
        }
    }

    #endregion

    #region Shapes

    public void DrawRect(float x, float y, float width, float height) {
        MoveTo(x, y);
        LineTo(x + width, y);
        LineTo(x + width, y + height);
        LineTo(x, y + height);
        LineTo(x, y);
    }

    public void DrawCircle(float x, float y, float radius) => DrawEllipse(x - radius, y - radius, radius * 2f, radius * 2f);

    /// <summary>
    /// Ellipse inside the given box, like Flash's drawEllipse. 8 quadratic curves (off from a true ellipse by &lt; 0.03% of the radius)
    /// </summary>
    public void DrawEllipse(float x, float y, float width, float height) {
        const int curves = 8;
        var rx = width / 2f;
        var ry = height / 2f;
        var cx = x + rx;
        var cy = y + ry;
        var step = MathF.Tau / curves;
        var controlScale = 1f / MathF.Cos(step / 2f); // control point where the tangents at both ends meet

        MoveTo(cx + rx, cy);
        for (var i = 1; i <= curves; i++) {
            var angle = i * step;
            var mid = angle - step / 2f;
            CurveTo(cx + MathF.Cos(mid) * rx * controlScale, cy + MathF.Sin(mid) * ry * controlScale,
                cx + MathF.Cos(angle) * rx, cy + MathF.Sin(angle) * ry);
        }
    }

    /// <summary>
    /// Regular polygon centred on (x, y), first point straight up then clockwise. Not part of Flash's api
    /// </summary>
    public void DrawRegularPolygon(float x, float y, float radius, int sides, float rotation = 0f) {
        if (sides < 3) {
            throw new ArgumentOutOfRangeException(nameof(sides), sides, "A polygon needs at least 3 sides");
        }

        DrawRegularPath(x, y, radius, radius, sides, rotation - MathF.PI / 2f);
    }

    private void DrawRegularPath(float cx, float cy, float rx, float ry, int segments, float startAngle) {
        var step = MathF.Tau / segments;
        MoveTo(cx + MathF.Cos(startAngle) * rx, cy + MathF.Sin(startAngle) * ry);
        for (var i = 1; i <= segments; i++) {
            var angle = startAngle + i * step;
            LineTo(cx + MathF.Cos(angle) * rx, cy + MathF.Sin(angle) * ry);
        }
    }

    #endregion

    #region Building

    /// <summary>
    /// Stores the current sub path as a fill item, closing it back to its start
    /// </summary>
    private void CloseSubPath() {
        // Ending on the start point closes the path with that last edge (which may be a curve), drop the duplicate point
        if (_path.Count > 1 && (_path[^1] - _path[0]).LengthSquared <= SamePointEpsilonSq) {
            _path.RemoveAt(_path.Count - 1);
        } else {
            _pathEdges.Add(new Edge(false, default, _edgeOutlineColor, _edgeGlowColor)); // implied straight closing edge, like Flash
        }

        var hasCurve = false;
        foreach (var edge in _pathEdges) {
            hasCurve |= edge.Curved;
        }

        // Two points can still enclose an area when an edge is curved (e.g. a lens)
        if (_path.Count >= 3 || (_path.Count == 2 && hasCurve)) {
            _items.Add(new DrawItem(ItemKind.Fill, _fillPoints.Count, _path.Count, _fillColor, _fillOutlineColor, default, default, 0f));
            _fillPoints.AddRange(_path);
            _fillEdges.AddRange(_pathEdges);
        }

        StartPath();
    }

    /// <summary>
    /// Rebuilds all items into the owner's buffer and refreshes its bounds
    /// </summary>
    private void Commit() {
        _vertices.Clear();

        foreach (var item in _items) {
            if (item.Kind == ItemKind.Fill) {
                BuildFill(item);
            } else {
                BuildLine(item);
            }
        }

        _renderData.EnsureLength(_vertices.Count);
        _vertices.CopyTo(_renderData.Buffer);
        _onChanged();
    }

    /// <summary>
    /// Builds one fill. Vertex Extra.x is the signed distance to the triangle's edge line, which interpolates exactly per pixel.
    /// Straight only fills (curves were flattened for outline/glow) get edge bands, see <see cref="BuildBandedFill"/>.
    /// Fills that keep exact curves (no outline/glow) fan from the centre: straight edges as one triangle, curved edges as plain
    /// fan triangle(s) up to the chord (or control point) plus a Loop-Blinn triangle start/control/end that cuts the exact curve
    /// </summary>
    private void BuildFill(DrawItem item) {
        var points = CollectionsMarshal.AsSpan(_fillPoints).Slice(item.Start, item.Count);
        var edges = CollectionsMarshal.AsSpan(_fillEdges).Slice(item.Start, item.Count);

        // Outline/glow bands need exact distances and outward growth, which curve triangles can't give: with either set,
        // curves become short straight edges. Without them curves stay exact per pixel at any scale
        if ((_glowWidth > 0f || _outlineWidth > 0f) && Flatten(points, edges)) {
            points = CollectionsMarshal.AsSpan(_flatPoints);
            edges = CollectionsMarshal.AsSpan(_flatEdges);
        }

        var count = points.Length;

        // Winding from the signed area with control points included (their sign matches the curved shape's)
        var area = 0f;
        var hasCurve = false;
        for (var i = 0; i < count; i++) {
            var b = points[(i + 1) % count];
            if (edges[i].Curved) {
                hasCurve = true;
                area += Cross(points[i], edges[i].Control) + Cross(edges[i].Control, b);
            } else {
                area += Cross(points[i], b);
            }
        }
        var outwardSign = area >= 0f ? 1f : -1f;
        _clipSign = outwardSign;

        // Outward unit normal of each edge's chord
        _normals.Clear();
        for (var i = 0; i < count; i++) {
            var dir = points[(i + 1) % count] - points[i];
            _normals.Add(dir.LengthSquared > 0f ? new Vector2(dir.Y, -dir.X).Normalized() * outwardSign : Vector2.Zero);
        }

        var center = FindFanCenter(points, edges);

        var valid = hasCurve ? BuildCurvedFill(item, points, edges, center) : BuildBandedFill(item, points, edges, center);
        if (!valid) {
            Logger.LogWarning("Fill path is not star shaped around its centre, its triangles will overlap");
        }
    }

    /// <summary>
    /// Every pixel needs the distance to its nearest edge, so the inside is split where the nearest edge changes (the straight
    /// skeleton): the edges are moved inwards together up to the band depth (outline width + AA margin), each one sweeping its
    /// own band, whose sides follow the corners' bisectors. When an edge shrinks to nothing it drops out and its neighbours meet
    /// at a new corner. Inside its band an edge is the nearest one, so its line distance is exact. What's left in the middle is
    /// fanned from the centre as plain fill, drawn first so the bands draw over it. Glow quads outside follow the outward
    /// bisectors the same way. Returns false if the fan folds (path not star shaped)
    /// </summary>
    private bool BuildBandedFill(DrawItem item, ReadOnlySpan<Vector2> points, ReadOnlySpan<Edge> edges, Vector2 center) {
        var count = points.Length;

        // Glow offsets: outward miters (distance 1 from both neighbouring edge lines) times the glow, limited so sharp corners don't spike
        _offsets.Clear();
        for (var i = 0; i < count; i++) {
            var n0 = _normals[(i + count - 1) % count];
            var n1 = _normals[i];
            var denom = 1f + Vector2.Dot(n0, n1);
            var offset = denom > 1e-4f ? (n0 + n1) * (_glowWidth / denom) : n1 * _glowWidth;
            if (offset.Length > _glowWidth * MiterLimit) {
                offset = offset.Normalized() * (_glowWidth * MiterLimit);
            }
            _offsets.Add(points[i] + offset);
        }

        SweepBands(points, _outlineWidth + BandMargin);

        var winding = 0;
        var valid = true;
        var inside = new Vector2(InsideDistance, CurveNone);

        // Plain fill first, what the bands didn't reach
        _buildOutlineColor = item.OutlineColor ?? _outlineColor;
        _buildGlowColor = _glowColor;
        if (_waveEdges.Count >= 3) {
            for (var k = 0; k < _wavePoints.Count; k++) {
                var a = _wavePoints[k];
                var b = _wavePoints[(k + 1) % _wavePoints.Count];
                if (Cross(a - center, b - center) == 0f) {
                    continue;
                }

                AddVertex(center, Vector2.Zero, inside, item.Color);
                AddVertex(a, Vector2.Zero, inside, item.Color);
                AddVertex(b, Vector2.Zero, inside, item.Color);
            }
        }

        // Edge bands
        foreach (var quad in _bandQuads) {
            var edge = edges[quad.Edge];
            _buildOutlineColor = edge.Outline ?? item.OutlineColor ?? _outlineColor;
            _buildGlowColor = edge.Glow ?? _glowColor;
            AddEdgeQuad(quad.A, quad.B, quad.C, quad.D, points[quad.Edge], _normals[quad.Edge], item.Color);
        }

        // Glow quads, and the winding check
        for (var i = 0; i < count; i++) {
            var next = (i + 1) % count;
            var a = points[i];
            var b = points[next];
            if (!CheckWinding(Cross(a - center, b - center), ref winding)) {
                valid = false;
            }

            if (_glowWidth <= 0f || a == b) {
                continue;
            }

            var edge = edges[i];
            _buildOutlineColor = edge.Outline ?? item.OutlineColor ?? _outlineColor;
            _buildGlowColor = edge.Glow ?? _glowColor;
            AddEdgeQuad(a, b, _offsets[next], _offsets[i], a, _normals[i], item.Color);
        }

        return valid;
    }

    /// <summary>
    /// Moves all edges inwards by <paramref name="depth"/> (each wavefront corner travels along its bisector), recording the
    /// quad each edge sweeps between events into <see cref="_bandQuads"/>. An edge that shrinks to nothing is removed and its
    /// neighbours continue from the point it collapsed to. The final wavefront is left in <see cref="_wavePoints"/>.
    /// Split events (a corner running into a far edge) aren't handled, they only happen in features thinner than ~2 depths
    /// </summary>
    private void SweepBands(ReadOnlySpan<Vector2> points, float depth) {
        var count = points.Length;
        _waveEdges.Clear();
        _wavePoints.Clear();
        _waveVelocities.Clear();
        _bandQuads.Clear();

        // Wavefront corner k sits between edges _waveEdges[k - 1] and _waveEdges[k], starting at point k
        for (var i = 0; i < count; i++) {
            _waveEdges.Add(i);
            _wavePoints.Add(points[i]);
            _waveVelocities.Add(InwardVelocity((i + count - 1) % count, i));
        }

        var time = 0f;
        for (var guard = 0; guard <= count && _waveEdges.Count >= 3; guard++) {
            var active = _waveEdges.Count;

            // Next edge to shrink to nothing
            var collapseTime = float.MaxValue;
            var collapse = -1;
            for (var k = 0; k < active; k++) {
                var e = _waveEdges[k];
                var k2 = (k + 1) % active;
                var dir = points[(e + 1) % count] - points[e];
                if (dir.LengthSquared <= 0f) {
                    continue;
                }
                dir.Normalize();

                var length = Vector2.Dot(_wavePoints[k2] - _wavePoints[k], dir);
                var rate = Vector2.Dot(_waveVelocities[k2] - _waveVelocities[k], dir);
                if (rate < -1e-6f) {
                    var t = MathF.Max(-length / rate, 0f);
                    if (t < collapseTime) {
                        collapseTime = t;
                        collapse = k;
                    }
                }
            }

            var finished = collapse < 0 || time + collapseTime >= depth;
            var step = finished ? depth - time : collapseTime;

            if (step > 1e-6f) {
                for (var k = 0; k < active; k++) {
                    var k2 = (k + 1) % active;
                    _bandQuads.Add(new BandQuad(_waveEdges[k], _wavePoints[k], _wavePoints[k2],
                        _wavePoints[k2] + _waveVelocities[k2] * step, _wavePoints[k] + _waveVelocities[k] * step));
                }

                for (var k = 0; k < active; k++) {
                    _wavePoints[k] += _waveVelocities[k] * step;
                }
                time += step;
            }

            if (finished) {
                break;
            }

            // Remove the collapsed edge, its end corner becomes the corner between its neighbours
            var merged = _wavePoints[(collapse + 1) % active];
            _waveEdges.RemoveAt(collapse);
            _wavePoints.RemoveAt(collapse);
            _waveVelocities.RemoveAt(collapse);

            var remaining = _waveEdges.Count;
            if (remaining < 3) {
                break;
            }

            var corner = collapse < remaining ? collapse : 0;
            _wavePoints[corner] = merged;
            _waveVelocities[corner] = InwardVelocity(_waveEdges[(corner + remaining - 1) % remaining], _waveEdges[corner]);
        }
    }

    /// <summary>
    /// Velocity of a wavefront corner between two edges moving inwards at speed 1: along the bisector, faster at sharp corners
    /// (capped, a ~180 degree turn back has no real bisector)
    /// </summary>
    private Vector2 InwardVelocity(int edgeBefore, int edgeAfter) {
        var n0 = _normals[edgeBefore];
        var n1 = _normals[edgeAfter];
        var denom = 1f + Vector2.Dot(n0, n1);
        var velocity = denom > 1e-4f ? -(n0 + n1) / denom : -n1 * MaxInwardSpeed;
        var speed = velocity.Length;
        return speed > MaxInwardSpeed ? velocity * (MaxInwardSpeed / speed) : velocity;
    }

    /// <summary>
    /// Quad a, b, c, d as two triangles, with distances to the edge line through <paramref name="edgeStart"/>
    /// </summary>
    private void AddEdgeQuad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Vector2 edgeStart, Vector2 normal, Color fill) {
        AddEdgeVertex(a, edgeStart, normal, fill);
        AddEdgeVertex(b, edgeStart, normal, fill);
        AddEdgeVertex(c, edgeStart, normal, fill);
        AddEdgeVertex(a, edgeStart, normal, fill);
        AddEdgeVertex(c, edgeStart, normal, fill);
        AddEdgeVertex(d, edgeStart, normal, fill);
    }

    /// <summary>
    /// Fan from the centre for fills that keep exact curves (no outline/glow, so only the anti-aliased edge needs a distance,
    /// which the edge's own line gives exactly there). Returns false if the fan folds
    /// </summary>
    private bool BuildCurvedFill(DrawItem item, ReadOnlySpan<Vector2> points, ReadOnlySpan<Edge> edges, Vector2 center) {
        var count = points.Length;
        var winding = 0;
        var valid = true;
        var inside = new Vector2(InsideDistance, CurveNone);

        for (var i = 0; i < count; i++) {
            var next = (i + 1) % count;
            var a = points[i];
            var b = points[next];
            var edge = edges[i];
            _buildOutlineColor = edge.Outline ?? item.OutlineColor ?? _outlineColor;
            _buildGlowColor = edge.Glow ?? _glowColor;

            if (!edge.Curved) {
                var cross = Cross(a - center, b - center);
                if (!CheckWinding(cross, ref winding)) {
                    valid = false;
                }

                if (cross != 0f) {
                    AddEdgeVertex(center, a, _normals[i], item.Color);
                    AddEdgeVertex(a, a, _normals[i], item.Color);
                    AddEdgeVertex(b, a, _normals[i], item.Color);
                }
                continue;
            }

            var q = edge.Control;
            var convex = Vector2.Dot(q - a, _normals[i]) > 0f; // control outside the chord

            if (convex) {
                var cross = Cross(a - center, b - center);
                if (!CheckWinding(cross, ref winding)) {
                    valid = false;
                }

                if (cross != 0f) {
                    AddVertex(center, Vector2.Zero, inside, item.Color);
                    AddVertex(a, Vector2.Zero, inside, item.Color);
                    AddVertex(b, Vector2.Zero, inside, item.Color);
                }
            } else {
                // Fan reaches the control point, the curve triangle adds the strip between it and the curve back
                if (!CheckWinding(Cross(a - center, q - center), ref winding) || !CheckWinding(Cross(q - center, b - center), ref winding)) {
                    valid = false;
                }

                AddVertex(center, Vector2.Zero, inside, item.Color);
                AddVertex(a, Vector2.Zero, inside, item.Color);
                AddVertex(q, Vector2.Zero, inside, item.Color);
                AddVertex(center, Vector2.Zero, inside, item.Color);
                AddVertex(q, Vector2.Zero, inside, item.Color);
                AddVertex(b, Vector2.Zero, inside, item.Color);
            }

            var mode = convex ? CurveConvex : CurveConcave;
            AddVertex(a, new Vector2(0f, 0f), new Vector2(0f, mode), item.Color);
            AddVertex(q, new Vector2(0.5f, 0f), new Vector2(0f, mode), item.Color);
            AddVertex(b, new Vector2(1f, 1f), new Vector2(0f, mode), item.Color);
        }

        return valid;
    }

    /// <summary>
    /// Fan centre: middle of the shape's kernel (the area every fan edge can be seen from), found by clipping a box with each
    /// fan edge's inner half plane. Straight edges and bulging curves fan to their chord, dipping curves to their control point.
    /// Regular shapes get their exact centre. Falls back to the average point if there's no kernel (not fannable, it warns later)
    /// </summary>
    private Vector2 FindFanCenter(ReadOnlySpan<Vector2> points, ReadOnlySpan<Edge> edges) {
        var count = points.Length;
        var average = Vector2.Zero;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        foreach (var point in points) {
            average += point;
            min = Vector2.ComponentMin(min, point);
            max = Vector2.ComponentMax(max, point);
        }
        average /= count;

        _kernel.Clear();
        _kernel.Add(min);
        _kernel.Add(new Vector2(max.X, min.Y));
        _kernel.Add(max);
        _kernel.Add(new Vector2(min.X, max.Y));

        for (var i = 0; i < count && _kernel.Count >= 3; i++) {
            var a = points[i];
            var b = points[(i + 1) % count];
            var edge = edges[i];
            if (edge.Curved && Vector2.Dot(edge.Control - a, _normals[i]) <= 0f) {
                ClipKernel(a, edge.Control);
                ClipKernel(edge.Control, b);
            } else {
                ClipKernel(a, b);
            }
        }

        if (_kernel.Count < 3) {
            return average;
        }

        var center = Vector2.Zero;
        foreach (var point in _kernel) {
            center += point;
        }
        center /= _kernel.Count;

        return center;
    }

    /// <summary>
    /// Keeps the part of the kernel on the inner side of the line a -> b (Sutherland-Hodgman, one edge)
    /// </summary>
    private void ClipKernel(Vector2 a, Vector2 b) {
        var dir = b - a;
        if (dir.LengthSquared <= SamePointEpsilonSq) {
            return;
        }

        // Inner side: against the outward normal, (dir.Y, -dir.X) * the fill's winding sign like _normals
        var inward = -new Vector2(dir.Y, -dir.X).Normalized() * _clipSign;

        _clipScratch.Clear();
        for (var i = 0; i < _kernel.Count; i++) {
            var p = _kernel[i];
            var q = _kernel[(i + 1) % _kernel.Count];
            var dp = Vector2.Dot(p - a, inward);
            var dq = Vector2.Dot(q - a, inward);

            if (dp >= -1e-4f) {
                _clipScratch.Add(p);
            }
            if ((dp >= -1e-4f) != (dq >= -1e-4f)) {
                _clipScratch.Add(p + (q - p) * (dp / (dp - dq)));
            }
        }

        _kernel.Clear();
        _kernel.AddRange(_clipScratch);
    }

    /// <summary>
    /// Copies the path into the flat lists with every curve split into ~<see cref="CurveSegmentLength"/> px straight edges.
    /// False (and nothing copied) if it has no curves
    /// </summary>
    private bool Flatten(ReadOnlySpan<Vector2> points, ReadOnlySpan<Edge> edges) {
        var hasCurve = false;
        foreach (var edge in edges) {
            hasCurve |= edge.Curved;
        }

        if (!hasCurve) {
            return false;
        }

        _flatPoints.Clear();
        _flatEdges.Clear();

        for (var i = 0; i < points.Length; i++) {
            var from = points[i];
            var edge = edges[i];
            var straight = edge with { Curved = false }; // pieces keep the curve's colours
            _flatPoints.Add(from);
            _flatEdges.Add(straight);

            if (!edge.Curved) {
                continue;
            }

            var to = points[(i + 1) % points.Length];
            var control = edge.Control;
            var length = (control - from).Length + (to - control).Length;
            var segments = Math.Clamp((int)MathF.Ceiling(length / CurveSegmentLength), 2, 64);
            for (var s = 1; s < segments; s++) { // the end point is the next path point
                var t = (float)s / segments;
                var u = 1f - t;
                _flatPoints.Add(u * u * from + 2f * u * t * control + t * t * to);
                _flatEdges.Add(straight);
            }
        }

        return true;
    }

    /// <summary>
    /// Every fan triangle must wind the same way, a flip means the path folds back over the centre
    /// </summary>
    private static bool CheckWinding(float cross, ref int winding) {
        var sign = Math.Sign(cross);
        if (sign == 0) {
            return true;
        }

        if (winding == 0) {
            winding = sign;
            return true;
        }

        return sign == winding;
    }

    /// <summary>
    /// Vertex whose Extra.x is its signed distance to the edge line through <paramref name="edgeStart"/>
    /// </summary>
    private void AddEdgeVertex(Vector2 position, Vector2 edgeStart, Vector2 normal, Color fill) =>
        AddVertex(position, Vector2.Zero, new Vector2(LineDistance(position, edgeStart, normal), CurveNone), fill);

    /// <summary>
    /// Signed distance from a point to the line through <paramref name="linePoint"/>, positive on the inside (against the outward normal)
    /// </summary>
    private static float LineDistance(Vector2 point, Vector2 linePoint, Vector2 outwardNormal) => Vector2.Dot(linePoint - point, outwardNormal);

    private void AddVertex(Vector2 position, Vector2 uv, Vector2 extra, Color fill) {
        _vertices.Add(new VertexUi(position, uv, fill, _buildOutlineColor) { Extra = extra, ColorChannel3 = _buildGlowColor });
    }

    private void BuildLine(DrawItem item) {
        var dir = item.To - item.From;
        var normal = new Vector2(-dir.Y, dir.X) / dir.Length * (item.Thickness / 2f);
        var extra = new Vector2(InsideDistance, CurveNone);

        AddVertex(item.From + normal, Vector2.Zero, extra, item.Color);
        AddVertex(item.To + normal, Vector2.Zero, extra, item.Color);
        AddVertex(item.To - normal, Vector2.Zero, extra, item.Color);
        AddVertex(item.From + normal, Vector2.Zero, extra, item.Color);
        AddVertex(item.To - normal, Vector2.Zero, extra, item.Color);
        AddVertex(item.From - normal, Vector2.Zero, extra, item.Color);
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    #endregion
}
