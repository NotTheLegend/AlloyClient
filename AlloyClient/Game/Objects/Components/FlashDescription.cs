namespace AlloyClient.Game.Objects.Components;

public readonly struct FlashDescription(double startTime, uint color, float periodSeconds, int repeats) {

    public readonly double StartTime = startTime;
    public readonly uint Color = color;
    public readonly double PeriodMs = periodSeconds * 1000.0;
    public readonly int Repeats = repeats;

    public bool DoneAt(double time) => time > StartTime + PeriodMs * Repeats;
    
    public uint Pack(double time) {
        if (PeriodMs <= 0 || DoneAt(time)) {
            return 0;
        }

        var t = (time - StartTime) % PeriodMs;
        var v = Math.Sin(t / PeriodMs * Math.PI);
        var mv = v * 0.5;

        var r = (byte) (Color >> 16);
        var g = (byte) (Color >> 8);
        var b = (byte) Color;
        var a = (byte) Math.Clamp(Math.Round(mv * 255.0), 0, 255);
        return new Color(r, g, b, a).PackedValue;
    }
}
