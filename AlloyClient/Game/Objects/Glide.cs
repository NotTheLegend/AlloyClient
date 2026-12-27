namespace AlloyClient.Game.Objects;

/// <summary>
/// How entities move towards their position on the last tick. The server has to know where they're shown, so it only depends
/// on time. Has to do the same as ScreenTracker on the server
/// </summary>
public readonly record struct Glide(Vector2 From, Vector2 To, int StartTime) {
    private const float Rate = 0.004f; // per ms

    public Vector2 GetPosition(double time) {
        return To + (From - To) * MathF.Exp(-Rate * (float)Math.Max(0, time - StartTime));
    }
}
