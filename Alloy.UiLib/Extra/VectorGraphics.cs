// <claude-generated/>

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.Common;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Extra;

public enum InvalidGraphicsBehavior {
    ThrowError,
    LogError,
    LogWarning,
    Nothing
}

/// <summary>
/// Flash style vector drawing (beginFill, moveTo, lineTo, curveTo, drawRect...) into a Shape/Sprite's vertex buffer.
/// Fills render with <see cref="Core.TextureType.Vector"/>: anti-aliased edges plus an optional outline and glow,
/// all from the per pixel distance to the shape's edge. Compared to Flash, everything is single pass triangles:
/// <list type="bullet">
/// <item>Each fill sub path is fanned from a centre point, so it must be star shaped (some point sees all of it, any convex shape does), no holes or self intersections.
/// A curve dipping in needs its control point visible from the centre too</item>
/// <item>Curves are quadratic and exact per pixel (Loop-Blinn), circles/ellipses are 8 of them</item>
/// <item>Outline/glow bands are exact on straight edges (mitered at corners). Along curves the distance is a first order estimate,
/// good while the band width is well under the curve's radius. Features thinner than about twice the outline width can't render cleanly</item>
/// <item>Outline width and glow are per object (like a Flash filter), set them before or after drawing. Outline colour can be set per fill, outline and glow colours per edge</item>
/// <item>Lines are one quad per segment with butt ends and no anti-aliasing, translucent lines double blend where segments meet. Curved lines are short segments</item>
/// <item>Glow doesn't count towards the object's size, anchor or hit area, like a Flash filter</item>
/// <item>No gradients yet</item>
/// </list>
/// </summary>
public sealed class VectorGraphics {

    private static readonly ILogger Logger = UiRender.LogFactory.CreateLogger(nameof(VectorGraphics));

    private const float InsideDistance = 1e5f; // renders as solid fill, far "inside" any outline band
    private const float MiterLimit = 4f; // max corner offset in glow widths, stops sharp corners spiking
    private const float BandMargin = 1.5f; // px past the outline the edge bands reach, room for its inner anti-aliasing
    private const float MaxMiter = 8f; // max corner miter length (1 = straight on), sharp corners' bands reach far along the bisector
    private const float CurveSegmentLength = 6f; // px per segment when a curve is drawn as lines
    private const float BoundsSlack = 1e-3f;
    private const float SamePointEpsilonSq = 1e-6f; // points closer than this are one point, float paths rarely land exactly

    // Vertex Extra.y, must match Ui.frag RenderVector
    private const float CurveNone = 0f; // Extra.x is the distance, used for anything rendered as plain fill
    private const float CurveConvex = 1f;  // bulges away from the centre, keeps the chord side of the curve
    private const float CurveConcave = -1f; // dips towards the centre, keeps the control point side

    public static InvalidGraphicsBehavior InvalidBehavior = InvalidGraphicsBehavior.ThrowError;

    private enum ItemKind : byte { Fill, Line }

    /// <param name="OwnOutline">The fill uses OutlineColor instead of the object's <see cref="SetOutline"/> colour</param>
    private readonly record struct DrawItem(ItemKind Kind, int Start, int Count, Color Color, bool OwnOutline, Color OutlineColor, Vector2 From, Vector2 To, float Thickness);

    /// <summary>
    /// Path edge from point i to i + 1, straight or a quadratic curve through <see cref="Control"/>.
    /// </summary>
    /// <param name="OwnColors">It uses Outline and Glow, from <see cref="EdgeStyle(Color, Color)"/>, instead of the fill's/object's colours</param>
    private readonly record struct Edge(bool Curved, Vector2 Control, bool OwnColors, Color Outline, Color Glow);

    private enum BandShape : byte { Straight, Convex, Concave }

    /// <summary>
    /// An edge's band polygon: outer and inner ends on the corner bisectors, plus a middle point for curves
    /// (offset control point, on the outer side for bulges, the inner side for dips)
    /// </summary>
    private readonly record struct Band(int Edge, BandShape Shape, Vector2 OuterA, Vector2 OuterB, Vector2 InnerA, Vector2 InnerB, Vector2 Mid);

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
    private readonly List<Vector2> _normals = [];
    private readonly List<Vector2> _startNormals = [];
    private readonly List<Vector2> _endNormals = [];
    private readonly List<Vector2> _miters = [];
    private readonly List<Band> _bands = [];
    private readonly List<Vector2> _inner = [];
    private readonly List<Vector2> _kernel = [];
    private readonly List<Vector2> _clipScratch = [];
    private float _clipSign = 1f; // outward normal sign of the fill being built

    private bool _filling;
    private Color _fillColor;
    private bool _fillOwnOutline;
    private Color _fillOutlineColor;
    private bool _edgeOwnColors;
    private Color _edgeOutlineColor;
    private Color _edgeGlowColor;
    private Color _buildOutlineColor; // colours of the edge being built
    private Color _buildGlowColor;

    private float _lineThickness = -1f; // < 0 = no line, like Flash's lineStyle() with no args
    private Color _lineColor;

    private float _outlineWidth;
    private Color _outlineColor;
    private float _glowWidth;
    private Color _glowColor;

    private Vector2 _pen;

    private Vector2 _boundsMin; // of everything drawn, without glow
    private Vector2 _boundsMax;

    internal VectorGraphics(RenderData renderData, Action onChanged) {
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

    public void BeginFill(Color color) => StartFill(color, false, Color.Transparent);

    public void BeginFill(Color color, Color outlineColor) => StartFill(color, true, outlineColor);

    private void StartFill(Color color, bool ownOutline, Color outlineColor) {
        if (_filling) {
            EndFill(); // Flash closes the previous fill
        }

        _filling = true;
        _fillColor = color;
        _fillOwnOutline = ownOutline;
        _fillOutlineColor = outlineColor;
        ResetEdgeStyle();
        StartPath();
    }

    /// <summary>
    /// Outline and glow colours for the fill edges drawn after this (LineTo/CurveTo and the closing edge), like changing Flash's
    /// lineStyle between lineTo calls. Widths still come from SetOutline/SetGlow. <see cref="ResetEdgeStyle"/> and BeginFill
    /// go back to the fill's/object's colours. Not part of Flash's api
    /// </summary>
    public void EdgeStyle(Color outlineColor, Color glowColor) {
        _edgeOwnColors = true;
        _edgeOutlineColor = outlineColor;
        _edgeGlowColor = glowColor;
    }

    public void EdgeStyle(uint outlineRgb, uint glowRgb, float outlineAlpha = 1f, float glowAlpha = 1f) =>
        EdgeStyle(Color.RGB(outlineRgb, outlineAlpha), Color.RGB(glowRgb, glowAlpha));

    public void ResetEdgeStyle() => _edgeOwnColors = false;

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
    /// Glow fading out over <paramref name="width"/> px outside every fill's edge. Applies to the whole object, 0 width removes it.
    /// Only visual, it doesn't change the object's bounds or hit area
    /// </summary>
    public void SetGlow(float width, uint rgb = 0, float alpha = 1f) {
        _glowWidth = MathF.Max(width, 0f);
        _glowColor = Color.RGB(rgb, alpha);
        Commit();
    }

    /// <summary>
    /// Shadow around every fill, like Flash's DropShadowFilter. It's drawn as the glow, so an object can only have one of them
    /// </summary>
    public void SetDropShadow(DropShadow shadow) {
        _glowWidth = MathF.Max(shadow.Width, 0f);
        _glowColor = shadow.EdgeColor;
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
            _pathEdges.Add(new Edge(false, default, _edgeOwnColors, _edgeOutlineColor, _edgeGlowColor));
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
            _pathEdges.Add(new Edge(true, control, _edgeOwnColors, _edgeOutlineColor, _edgeGlowColor));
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

        var line = new DrawItem(ItemKind.Line, 0, 0, _lineColor, false, default, from, to, _lineThickness);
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

    /// <summary>
    /// Rectangle with its corners cut off diagonally. Not part of Flash's api
    /// </summary>
    public void DrawCutRect(float x, float y, float width, float height, float cut) {
        MoveTo(x + cut, y);
        LineTo(x + width - cut, y);
        LineTo(x + width, y + cut);
        LineTo(x + width, y + height - cut);
        LineTo(x + width - cut, y + height);
        LineTo(x + cut, y + height);
        LineTo(x, y + height - cut);
        LineTo(x, y + cut);
        LineTo(x + cut, y);
    }

    public void DrawCircle(float x, float y, float radius) => DrawEllipse(x - radius, y - radius, radius * 2f, radius * 2f);

    /// <summary>
    /// Ellipse inside the given box, like Flash's drawEllipse. 8 quadratic curves (off from a true ellipse by up to 0.32% of the radius)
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
            _pathEdges.Add(new Edge(false, default, _edgeOwnColors, _edgeOutlineColor, _edgeGlowColor)); // implied straight closing edge, like Flash
        }

        var hasCurve = false;
        foreach (var edge in _pathEdges) {
            hasCurve |= edge.Curved;
        }

        // Two points can still enclose an area when an edge is curved (e.g. a lens)
        if (_path.Count >= 3 || (_path.Count == 2 && hasCurve)) {
            _items.Add(new DrawItem(ItemKind.Fill, _fillPoints.Count, _path.Count, _fillColor, _fillOwnOutline, _fillOutlineColor, default, default, 0f));
            _fillPoints.AddRange(_path);
            _fillEdges.AddRange(_pathEdges);
        }

        StartPath();
    }

    /// <summary>
    /// Rebuilds all items into the owner's buffer and measures its bounds
    /// </summary>
    private void Commit() {
        using var _ = AlloyTrace.Measure(UiLibEvents.BuildVector);
        _vertices.Clear();
        _boundsMin = _boundsMax = Vector2.Zero; // always includes the origin, like RenderData.UpdateBounds

        var items = CollectionsMarshal.AsSpan(_items);
        for (var i = 0; i < items.Length; i++) {
            if (items[i].Kind == ItemKind.Fill) {
                BuildFill(items[i]);
                MeasureFill(items[i]);
                continue;
            }

            // Consecutive segments that carry on from each other (same style) are one polyline, so they get joined corners
            var run = 1;
            while (i + run < items.Length && ContinuesLine(items[i + run - 1], items[i + run])) {
                run++;
            }
            var start = _vertices.Count;
            BuildPolyline(items.Slice(i, run));
            for (var k = start; k < _vertices.Count; k++) { // lines have no glow, so their vertices are their size
                Measure(_vertices[k].Position);
            }
            i += run - 1;
        }

        _renderData.EnsureLength(_vertices.Count);
        _vertices.CopyTo(_renderData.Buffer);

        // Whole pixels, with some slack so rounding errors (39.99999) don't lose one
        _renderData.SelfBounds = new Bounds((int)(_boundsMin.X - BoundsSlack), (int)(_boundsMin.Y - BoundsSlack),
            (int)(_boundsMax.X + BoundsSlack), (int)(_boundsMax.Y + BoundsSlack));
        _onChanged();
    }

    private void Measure(Vector2 point) {
        _boundsMin = Vector2.ComponentMin(_boundsMin, point);
        _boundsMax = Vector2.ComponentMax(_boundsMax, point);
    }

    /// <summary>
    /// Adds a fill's path to the bounds. Uses the path instead of the vertices, those also cover the glow and curve control points
    /// </summary>
    private void MeasureFill(in DrawItem item) {
        for (var i = 0; i < item.Count; i++) {
            var a = _fillPoints[item.Start + i];
            Measure(a);

            var edge = _fillEdges[item.Start + i];
            if (!edge.Curved) {
                continue;
            }

            // Furthest the curve gets on each axis, where its derivative is 0
            var b = _fillPoints[item.Start + (i + 1) % item.Count];
            var bend = a - 2f * edge.Control + b;
            MeasureCurve(a, edge.Control, b, (a.X - edge.Control.X) / bend.X);
            MeasureCurve(a, edge.Control, b, (a.Y - edge.Control.Y) / bend.Y);
        }
    }

    private void MeasureCurve(Vector2 a, Vector2 control, Vector2 b, float t) {
        if (t is > 0f and < 1f) { // false for NaN/infinity, no turning point on that axis
            var u = 1f - t;
            Measure(u * u * a + 2f * u * t * control + t * t * b);
        }
    }

    /// <summary>
    /// Builds one fill. Every pixel near the edge needs its distance to the nearest edge, so each edge (a straight segment or a
    /// whole curve) gets one band polygon from its glow side to its inner band depth (outline width + AA margin), with sides on
    /// the corner bisectors, where the nearest edge changes. Straight bands carry the distance to their line (Extra.x), curve
    /// bands the curve's Loop-Blinn (u, v) extended over the polygon, the shader turns u^2 - v into a distance. On the side a
    /// curve bulges to, the band follows the curve's control legs (offset), which always enclose it, on the other a straight
    /// line does. What the bands leave in the middle is fanned as plain fill, sharing their edges so nothing draws twice
    /// </summary>
    private void BuildFill(DrawItem item) {
        var points = CollectionsMarshal.AsSpan(_fillPoints).Slice(item.Start, item.Count);
        var edges = CollectionsMarshal.AsSpan(_fillEdges).Slice(item.Start, item.Count);
        var count = points.Length;

        // Winding from the signed area with control points included (their sign matches the curved shape's)
        var area = 0f;
        for (var i = 0; i < count; i++) {
            var b = points[(i + 1) % count];
            if (edges[i].Curved) {
                area += Cross(points[i], edges[i].Control) + Cross(edges[i].Control, b);
            } else {
                area += Cross(points[i], b);
            }
        }
        var outwardSign = area >= 0f ? 1f : -1f;
        _clipSign = outwardSign;

        // Outward normals: of each edge's chord, and of its tangent at both ends (same as the chord's for straight edges)
        _normals.Clear();
        _startNormals.Clear();
        _endNormals.Clear();
        for (var i = 0; i < count; i++) {
            var a = points[i];
            var b = points[(i + 1) % count];
            var edge = edges[i];
            var chord = Direction(b - a, Vector2.Zero);
            _normals.Add(OutwardNormal(chord, outwardSign));
            _startNormals.Add(OutwardNormal(edge.Curved ? Direction(edge.Control - a, chord) : chord, outwardSign));
            _endNormals.Add(OutwardNormal(edge.Curved ? Direction(b - edge.Control, chord) : chord, outwardSign));
        }

        var center = FindFanCenter(points, edges);
        if (!CheckFan(points, edges, center)) {
            const string invalidMessage = "Fill path is not star shaped around its centre, its triangles will overlap";
            switch (InvalidBehavior) {
                case InvalidGraphicsBehavior.ThrowError:
                    throw new InvalidOperationException(invalidMessage);
                case InvalidGraphicsBehavior.LogError when Logger.IsEnabled(LogLevel.Error):
                    Logger.LogError("{Message}{NewLine}{Location}", invalidMessage, Environment.NewLine, ErrorUtils.GetCallerStackTrace());
                    break;
                case InvalidGraphicsBehavior.LogWarning when Logger.IsEnabled(LogLevel.Warning):
                    Logger.LogWarning("{Message}{NewLine}at {Location}", invalidMessage, Environment.NewLine, ErrorUtils.GetCallerLocation());
                    break;
            }
        }

        // Corner i sits between edge i - 1's end and edge i's start
        _miters.Clear();
        for (var i = 0; i < count; i++) {
            _miters.Add(Miter(_endNormals[(i + count - 1) % count], _startNormals[i]));
        }

        var depth = _outlineWidth + BandMargin;
        _bands.Clear();
        _inner.Clear();

        for (var i = 0; i < count; i++) {
            var next = (i + 1) % count;
            var a = points[i];
            var b = points[next];
            var edge = edges[i];
            var length = (b - a).Length;
            if (length <= 0f) {
                continue;
            }

            // Inner ends on the bisectors. If they'd meet before the full depth (short edge, sharp corners) the band stops there
            var rate = Vector2.Dot(_miters[next] - _miters[i], (b - a) / length);
            var t = rate > 0f ? MathF.Min(depth, length / rate) : depth;
            var innerA = a - _miters[i] * t;
            var innerB = b - _miters[next] * t;
            var outerA = a + GlowOffset(_miters[i]);
            var outerB = b + GlowOffset(_miters[next]);

            var shape = BandShape.Straight;
            var mid = Vector2.Zero;
            if (edge.Curved && MathF.Abs(Cross(edge.Control - a, b - a)) > 1e-4f * length * length) {
                var controlMiter = Miter(_startNormals[i], _endNormals[i]);
                if (Vector2.Dot(edge.Control - a, _normals[i]) > 0f) {
                    shape = BandShape.Convex;
                    mid = edge.Control + GlowOffset(controlMiter); // bulges out: the outer side follows the control legs
                } else {
                    shape = BandShape.Concave;
                    mid = edge.Control - controlMiter * t; // dips in: the inner side does
                }
            }

            _bands.Add(new Band(i, shape, outerA, outerB, innerA, innerB, mid));
            _inner.Add(innerA);
            if (shape == BandShape.Concave) {
                _inner.Add(mid);
            }
            _inner.Add(innerB);
        }

        var fillOutline = item.OwnOutline ? item.OutlineColor : _outlineColor;

        // Plain fill in the middle, from a point inside what's left (skipped if the bands met in the middle)
        if (TryInnerCenter(out var innerCenter)) {
            var inside = new Vector2(InsideDistance, CurveNone);
            _buildOutlineColor = fillOutline;
            _buildGlowColor = _glowColor;
            for (var k = 0; k < _inner.Count; k++) {
                var a = _inner[k];
                var b = _inner[(k + 1) % _inner.Count];
                if (Cross(a - innerCenter, b - innerCenter) == 0f) {
                    continue;
                }

                AddVertex(innerCenter, Vector2.Zero, inside, item.Color);
                AddVertex(a, Vector2.Zero, inside, item.Color);
                AddVertex(b, Vector2.Zero, inside, item.Color);
            }
        }

        // Bands, triangulated outer chain against inner chain so their bisector sides stay edges
        foreach (var band in _bands) {
            var edge = edges[band.Edge];
            _buildOutlineColor = edge.OwnColors ? edge.Outline : fillOutline;
            _buildGlowColor = edge.OwnColors ? edge.Glow : _glowColor;

            var a = points[band.Edge];
            var b = points[(band.Edge + 1) % count];
            var (oa, ob, ia, ib, m) = (band.OuterA, band.OuterB, band.InnerA, band.InnerB, band.Mid);

            switch (band.Shape) {
                case BandShape.Straight:
                    AddEdgeQuad(oa, ob, ib, ia, a, _normals[band.Edge], item.Color);
                    break;
                case BandShape.Convex:
                    AddCurveTriangle(oa, m, ia, a, edge.Control, b, CurveConvex, item.Color);
                    AddCurveTriangle(m, ib, ia, a, edge.Control, b, CurveConvex, item.Color);
                    AddCurveTriangle(m, ob, ib, a, edge.Control, b, CurveConvex, item.Color);
                    break;
                case BandShape.Concave:
                    AddCurveTriangle(oa, ob, m, a, edge.Control, b, CurveConcave, item.Color);
                    AddCurveTriangle(oa, m, ia, a, edge.Control, b, CurveConcave, item.Color);
                    AddCurveTriangle(ob, ib, m, a, edge.Control, b, CurveConcave, item.Color);
                    break;
            }
        }
    }

    /// <summary>
    /// Every fan triangle (straight edges and bulging curves to their chord, dipping curves to their control point) must wind
    /// the same way around the centre, false means the path isn't star shaped around it
    /// </summary>
    private bool CheckFan(ReadOnlySpan<Vector2> points, ReadOnlySpan<Edge> edges, Vector2 center) {
        var winding = 0;
        var valid = true;
        for (var i = 0; i < points.Length; i++) {
            var a = points[i];
            var b = points[(i + 1) % points.Length];
            var edge = edges[i];
            if (edge.Curved && Vector2.Dot(edge.Control - a, _normals[i]) <= 0f) {
                valid &= CheckWinding(Cross(a - center, edge.Control - center), ref winding);
                valid &= CheckWinding(Cross(edge.Control - center, b - center), ref winding);
            } else {
                valid &= CheckWinding(Cross(a - center, b - center), ref winding);
            }
        }
        return valid;
    }

    /// <summary>
    /// Centre for the plain fill fan: middle of the inner polygon's kernel. False if the polygon has no area left
    /// </summary>
    private bool TryInnerCenter(out Vector2 center) {
        var area = 0f;
        var average = Vector2.Zero;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (var k = 0; k < _inner.Count; k++) {
            var point = _inner[k];
            area += Cross(point, _inner[(k + 1) % _inner.Count]);
            average += point;
            min = Vector2.ComponentMin(min, point);
            max = Vector2.ComponentMax(max, point);
        }

        center = _inner.Count > 0 ? average / _inner.Count : Vector2.Zero;
        if (_inner.Count < 3 || MathF.Abs(area) < 1e-3f) {
            return false;
        }

        _kernel.Clear();
        _kernel.Add(min);
        _kernel.Add(new Vector2(max.X, min.Y));
        _kernel.Add(max);
        _kernel.Add(new Vector2(min.X, max.Y));
        for (var k = 0; k < _inner.Count && _kernel.Count >= 3; k++) {
            ClipKernel(_inner[k], _inner[(k + 1) % _inner.Count]);
        }

        if (_kernel.Count >= 3) {
            var sum = Vector2.Zero;
            foreach (var point in _kernel) {
                sum += point;
            }
            center = sum / _kernel.Count;
        }
        return true; // no kernel: the average, it overlaps but only on shapes that warn
    }

    /// <summary>
    /// Outward vector reaching distance 1 from both edge lines with these outward normals (the miter), capped for sharp corners
    /// </summary>
    private static Vector2 Miter(Vector2 n0, Vector2 n1) {
        var denom = 1f + Vector2.Dot(n0, n1);
        var miter = denom > 1e-4f ? (n0 + n1) / denom : n1 * MaxMiter; // ~180 degree turn back, no real bisector
        var length = miter.Length;
        return length > MaxMiter ? miter * (MaxMiter / length) : miter;
    }

    /// <summary>
    /// Corner offset for the glow, limited so sharp corners don't spike
    /// </summary>
    private Vector2 GlowOffset(Vector2 miter) {
        var offset = miter * _glowWidth;
        var limit = _glowWidth * MiterLimit;
        return offset.LengthSquared > limit * limit ? offset.Normalized() * limit : offset;
    }

    private static Vector2 Direction(Vector2 vector, Vector2 fallback) =>
        vector.LengthSquared > 0f ? vector.Normalized() : fallback;

    private static Vector2 OutwardNormal(Vector2 direction, float outwardSign) => new Vector2(direction.Y, -direction.X) * outwardSign;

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
    /// Triangle of a curve's band. Uv is the curve's Loop-Blinn mapping (start (0,0), control (0.5,0), end (1,1)) extended
    /// linearly to the vertex, so the shader's u^2 - v is the same curve anywhere in the band
    /// </summary>
    private void AddCurveTriangle(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 start, Vector2 control, Vector2 end, float mode, Color fill) {
        var e1 = control - start;
        var e2 = end - start;
        var det = Cross(e1, e2);

        void Add(Vector2 position) {
            var rel = position - start;
            var s = Cross(rel, e2) / det; // position = start + s * e1 + t * e2
            var t = Cross(e1, rel) / det;
            AddVertex(position, new Vector2(0.5f * s + t, t), new Vector2(0f, mode), fill);
        }

        Add(p0);
        Add(p1);
        Add(p2);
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
        _vertices.Add(new VertexUi(position, uv, fill, _buildOutlineColor) { Extra = new Vector4(extra.X, extra.Y, 0f, 0f), ColorChannel3 = _buildGlowColor });
    }

    private static bool ContinuesLine(in DrawItem previous, in DrawItem next) =>
        next.Kind == ItemKind.Line && next.From == previous.To && next.Thickness == previous.Thickness && next.Color == previous.Color;

    /// <summary>
    /// Joined line segments: mitered corners (capped like the glow, so very sharp turns get shortened), butt ends, and closed
    /// if it ends where it started. Each segment is two halves, centre line to each side, with the distance to that side so
    /// the shader anti-aliases the edges. Outline colour = line colour and no glow colour, so outline/glow never show on lines
    /// </summary>
    private void BuildPolyline(ReadOnlySpan<DrawItem> segments) {
        var count = segments.Length;
        var half = segments[0].Thickness / 2f;
        var color = segments[0].Color;
        var closed = count > 2 && (segments[^1].To - segments[0].From).LengthSquared <= SamePointEpsilonSq; // float paths rarely land exactly
        _buildOutlineColor = color;
        _buildGlowColor = Color.Transparent;

        // Left normal of each segment, and the miter (distance 1 from both sides' lines) at each joint
        _normals.Clear();
        foreach (var segment in segments) {
            var dir = Direction(segment.To - segment.From, Vector2.UnitX);
            _normals.Add(new Vector2(-dir.Y, dir.X));
        }

        _miters.Clear();
        for (var k = 0; k <= count; k++) {
            Vector2 miter;
            if (k == 0 || k == count) {
                miter = closed ? JoinMiter(_normals[count - 1], _normals[0]) : _normals[k == 0 ? 0 : count - 1];
            } else {
                miter = JoinMiter(_normals[k - 1], _normals[k]);
            }
            _miters.Add(miter * half);
        }

        for (var k = 0; k < count; k++) {
            var a = segments[k].From;
            var b = segments[k].To;
            var normal = _normals[k];
            var leftA = a + _miters[k];
            var leftB = b + _miters[k + 1];
            var rightA = a - _miters[k];
            var rightB = b - _miters[k + 1];

            // Left half: distance to the left side line, right half: to the right side line
            AddEdgeQuad(a, b, leftB, leftA, a + normal * half, normal, color);
            AddEdgeQuad(b, a, rightA, rightB, a - normal * half, -normal, color);
        }
    }

    /// <summary>
    /// Miter for a line joint between segments with left normals n0 and n1, limited so sharp turns don't spike
    /// </summary>
    private static Vector2 JoinMiter(Vector2 n0, Vector2 n1) {
        var denom = 1f + Vector2.Dot(n0, n1);
        var miter = denom > 1e-4f ? (n0 + n1) / denom : n1;
        var length = miter.Length;
        return length > MiterLimit ? miter * (MiterLimit / length) : miter;
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    #endregion
}
