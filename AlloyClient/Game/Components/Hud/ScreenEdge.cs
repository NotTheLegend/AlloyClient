namespace AlloyClient.Game.Components.Hud;

/// <summary> For arrows that point at something that's off the screen </summary>
public static class ScreenEdge {

    private const int Margin = 5;

    /// <summary> Where the line from our player to the target leaves the screen </summary>
    /// <param name="area"> The part of the screen that isn't behind the HUD </param>
    /// <param name="angle"> From the edge to the inside in degrees, what's next to the edge always fits </param>
    /// <returns> False if the target is on the screen </returns>
    public static bool TryGetExit(in Camera camera, Vector2 target, Vector2i screen, Vector2 area, out Vector2i position, out float angle) {
        position = Vector2i.Zero;
        angle = 0;
        var start = camera.WorldToScreen(Map.LocalPlayer.Position, screen).ToVector2();
        var line = camera.WorldToScreen(target, screen).ToVector2() - start;
        var progress = Math.Min(GetExit(start.X, line.X, area.X), GetExit(start.Y, line.Y, area.Y));
        if (progress >= 1) {
            return false;
        }

        var exit = start + line * progress;
        position = new Vector2i((int)exit.X, (int)exit.Y);
        angle = MathF.Atan2(-line.Y, -line.X) * MathHelper.RadToDeg;

        if (exit.X < Margin) {
            angle = Math.Clamp(angle, -45, 45);
        } else if (exit.X > area.X - Margin) {
            angle = angle > 0 ? Math.Max(angle, 135) : Math.Min(angle, -135);
        }

        if (exit.Y < Margin) {
            angle = Math.Clamp(angle, 45, 135);
        } else if (exit.Y > area.Y - Margin) {
            angle = Math.Clamp(angle, -135, -45);
        }

        return true;
    }

    // How much of the line is inside, more than 1 if it never leaves
    private static float GetExit(float start, float length, float size) => length switch {
        > 0 => (size - start) / length,
        < 0 => -start / length,
        _ => float.MaxValue
    };
}
