using Alloy.UiLib.Core;

namespace Alloy.UiLib.Extra;

public struct PolygonConfig {
    public int X = 0;
    public int Y = 0;
    public float Alpha = 1.0f;
    public UiAnchor Anchor = UiAnchor.None;
    public bool MouseEnabled = true;

    public PolygonConfig() { }
}

/// <summary>
/// Plain drawable shape, the equivalent of Flash's <c>new Shape()</c> + <c>shape.graphics</c>
/// </summary>
public sealed class Polygon : Shape {

    public new VectorGraphics Graphics => base.Graphics;

    public Polygon() : this(new PolygonConfig()) { }

    public Polygon(PolygonConfig config) {
        X = config.X;
        Y = config.Y;
        Alpha = config.Alpha;
        Anchor = config.Anchor;
        MouseEnabled = config.MouseEnabled;
        TextureId = TextureType.Vector; // informational, Graphics forces vector rendering
        HitboxType = CollisionType.Vertices; // hit area follows the drawn triangles, not the bounding box
    }
}
