namespace AlloyClient.Utils;

// The server has the same one with the same seed, so both get the same numbers as long as they ask for them equally often
public sealed class ClientRandom(uint seed) {

    private uint _seed = seed;

    /// <summary> Both limits are included </summary>
    public int NextRange(int min, int max) => min + (int)(Next() % (uint)(Math.Max(min, max) - min + 1));

    private uint Next() {
        var lb = 16807 * (_seed & 0xFFFF);
        var hb = 16807 * (_seed >> 16);
        lb += (hb & 32767) << 16;
        lb += hb >> 15;
        if (lb > 2147483647)
            lb -= 2147483647;
        return _seed = lb;
    }
}
