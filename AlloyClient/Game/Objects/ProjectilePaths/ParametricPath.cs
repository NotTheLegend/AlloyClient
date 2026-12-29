using AlloyClient.Networking;

namespace AlloyClient.Game.Objects.ProjectilePaths;

/// <summary>
///     Draws an infinity symbol around the start position. Four consecutive projectiles cover both directions of both sides.
/// </summary>
public class ParametricPath : ProjectilePathSegment
{
    private float magnitude;

    public ParametricPath() : base(PathType.ParametricPath) { }

    public ParametricPath(float magnitude, float? angle = null, int? lifetimeMs = null, int? timeOffset = null, params PathSegmentModifier[] mods)
        : base(PathType.ParametricPath, 0, angle, lifetimeMs, timeOffset, mods)
    {
        this.magnitude = magnitude;
    }

    public override Vector2 PositionAt(float elapsedLifetimeMs)
    {
        if (TimeOffset > 0 && elapsedLifetimeMs < TimeOffset)
            return Vector2.Zero;

        elapsedLifetimeMs -= TimeOffset;

        ApplyModifiers(ref elapsedLifetimeMs);

        var turn = elapsedLifetimeMs / LifetimeMs * 2 * MathF.PI;
        var x = MathF.Sin(turn) * (Info.ProjId % 2 == 1 ? 1 : -1);
        var y = MathF.Sin(2 * turn) * (Info.ProjId % 4 < 2 ? 1 : -1);
        var (sin, cos) = MathF.SinCos(Angle);
        return new Vector2(x * cos - y * sin, x * sin + y * cos) * magnitude;
    }

    public override void Read(ref SpanReader rdr)
    {
        base.Read(ref rdr);
        magnitude = rdr.ReadSingle();
    }
}
