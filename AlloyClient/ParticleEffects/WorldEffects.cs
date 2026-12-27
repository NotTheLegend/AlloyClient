using AlloyClient.Game;
using AlloyClient.Utils;

namespace AlloyClient.ParticleEffects;

/// <summary> Effects from the server that only have to create particles once </summary>
public static class WorldEffects {

    private const int CirclePoints = 24;
    private const int ConePoints = 7;
    private const float ConeArc = MathF.PI / 3;
    private const int LinePoints = 30;
    private const int PoisonPoints = 10;
    private const int LightningSize = 200;
    private const int CollisionPoints = 3;

    // Bigger ones get more particles
    public static void Nova(Vector2 center, float radius, uint color) {
        var points = GetCount(4 + (int)(radius * 2));
        for (var i = 0; i < points; i++) {
            AddSparker(center, center + FromAngle(i * MathHelper.TwoPi / points) * radius, color, 200);
        }
    }

    public static void Burst(Vector2 center, float radius, uint color) {
        var points = GetCount(CirclePoints);
        for (var i = 0; i < points; i++) {
            AddSparker(center, center + FromAngle(i * MathHelper.TwoPi / points) * radius, color, Random.Shared.Next(100, 300));
        }
    }

    // A burst that goes inwards
    public static void Collapse(Vector2 center, float radius, uint color) {
        var points = GetCount(CirclePoints);
        for (var i = 0; i < points; i++) {
            AddSparker(center + FromAngle(i * MathHelper.TwoPi / points) * radius, center, color, 200);
        }
    }

    public static void ConeBlast(Vector2 start, Vector2 target, uint color) {
        var aim = MathF.Atan2(target.Y - start.Y, target.X - start.X);
        var radius = Vector2.Distance(start, target);
        var points = GetCount(ConePoints);
        for (var i = 0; i < points; i++) {
            AddSparker(start, start + FromAngle(aim - ConeArc / 2 + i * ConeArc / points) * radius, color, 100);
        }
    }

    public static void Line(Vector2 start, Vector2 end, uint color) {
        var points = GetCount(LinePoints);
        for (var i = 0; i < points; i++) {
            AddSpark(Vector2.Lerp(start, end, (float)i / points), 100, color, 700, 1f);
        }
    }

    // Starts and ends at the exact positions, the middle is all over the place. Fades out from the end to the start
    public static void Lightning(Vector2 start, Vector2 end, uint color) {
        var distance = Vector2.Distance(start, end);
        var points = GetCount((int)(distance * 3));
        for (var i = 0; i < points; i++) {
            var spread = distance / 200f * Math.Min(i, points - i);
            var offset = new Vector2(Random.Shared.PlusMinus(spread), Random.Shared.PlusMinus(spread));
            AddSpark(Vector2.Lerp(start, end, (float)i / points) + offset, LightningSize, color, 1000 - i * 900 / points, 0f);
        }
    }

    public static void Poison(Vector2 position, uint color) {
        var points = GetCount(PoisonPoints);
        for (var i = 0; i < points; i++) {
            AddSpark(position, 100, color, 400, 4f, 0.75f);
        }
    }

    /// <summary> A shot that hit something, it bounces back a bit </summary>
    /// <param name="velocity"> Of the shot, in tiles per second </param>
    public static void Collision(Vector2 position, Vector2 velocity, uint color) {
        var points = GetCount(CollisionPoints);
        for (var i = 0; i < points; i++) {
            var spread = new Vector2(Random.Shared.PlusMinus(1.6f), Random.Shared.PlusMinus(1.6f));
            var speed = velocity * -0.13f + spread;
            Map.AddParticleEffect(new SparkEffect(100, color, Random.Shared.Next(200, 300), 0.5f, speed.X, speed.Y, position.X, position.Y, false));
        }
    }

    public static int GetCount(int count) => Math.Max(1, Settings.ReducedParticles ? count / 2 : count);

    private static Vector2 FromAngle(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    private static void AddSparker(Vector2 start, Vector2 end, uint color, int lifetime) => Map.AddParticleEffect(new SparkerEffect(100, color, lifetime, start, end));

    // Goes in a random direction
    private static void AddSpark(Vector2 position, int size, uint color, int lifetime, float speed, float z = 0.5f) {
        Map.AddParticleEffect(new SparkEffect(size, color, lifetime, z, Random.Shared.PlusMinus(speed), Random.Shared.PlusMinus(speed), position.X, position.Y));
    }
}
