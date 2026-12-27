namespace AlloyClient.Networking.Structs.DataObjects;

/// <summary> Where something was at some point of the <see cref="Game.PlayerTimeline"/> </summary>
public readonly record struct TimedPosition(int Time, Vector2 Position) {

    public static Vector2 Lerp(TimedPosition from, TimedPosition to, int time) {
        if (from.Time == to.Time) {
            return to.Position;
        }

        return Vector2.Lerp(from.Position, to.Position, Math.Clamp((time - from.Time) / (float)(to.Time - from.Time), 0f, 1f));
    }

    public void Write(ref SpanWriter writer) {
        writer.Write(Time);
        writer.Write(Position.X);
        writer.Write(Position.Y);
    }
}
