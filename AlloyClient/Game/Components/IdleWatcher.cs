using AlloyClient.Game.Objects;

namespace AlloyClient.Game.Components;

/// <summary> Keeps track of how long the player didn't touch the mouse or keyboard </summary>
public sealed class IdleWatcher {

    private const int FirstWarning = 10; // in minutes
    private const int SecondWarning = 15;
    private const int MaxIdle = 20;
    private const double MsPerMinute = 60 * 1000;

    private double _idleMs;

    public void Reset() => _idleMs = 0;

    /// <returns> True once it's time to leave </returns>
    public bool Update(double elapsedMs) {
        var previous = (int)(_idleMs / MsPerMinute);
        _idleMs += elapsedMs;
        var minutes = (int)(_idleMs / MsPerMinute);
        if (minutes >= MaxIdle) {
            Player.AddErrorLine($"You have been idle for {MaxIdle} minutes, disconnecting.");
            return true;
        }

        if (minutes != previous && minutes is FirstWarning or SecondWarning) {
            Player.AddErrorLine($"You have been idle for {minutes} minutes, you will be disconnected if you are idle for more than {MaxIdle} minutes.");
        }

        return false;
    }
}
