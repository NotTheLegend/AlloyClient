using StbVorbisSharp;

namespace Alloy.Audio.Utils;

/// <summary> Measures how loud a song sounds as a whole, the same way as streaming services (ITU-R BS.1770) </summary>
internal static class LoudnessMeter {

    private const double TargetLufs = -18d; // songs are only turned down, so it has to be a quiet one
    private const double SilenceLufs = -70d;
    private const double QuietPartsLu = -10d; // anything this far below the average doesn't count
    private const int StepsPerSecond = 10;
    private const int StepsPerBlock = 4;

    /// <summary> Decodes the entire song, so it shouldn't be used from the audio thread </summary>
    /// <param name="pinnedData"> Can be shared with other decoders, it's only read </param>
    internal static float MeasureGain(byte[] pinnedData) {
        using var vorbis = Vorbis.FromMemory(pinnedData);
        var loudness = GetLoudness(GetBlocks(vorbis));
        return (float)Math.Min(1d, Math.Pow(10d, (TargetLufs - loudness) / 20d)); // OpenAL doesn't go above 1
    }

    // The energy of every 400ms, each one starts 100ms after the last
    private static List<double> GetBlocks(Vorbis vorbis) {
        var channels = vorbis.Channels;
        var filters = new WeightingFilter[channels];
        for (var i = 0; i < channels; i++) {
            filters[i] = new WeightingFilter(vorbis.SampleRate);
        }

        var framesPerStep = vorbis.SampleRate / StepsPerSecond;
        var steps = new List<double>();
        var energy = 0d;
        var frames = 0;

        while (true) {
            vorbis.SubmitBuffer();
            if (vorbis.Decoded == 0) {
                break;
            }

            var samples = vorbis.SongBuffer.AsSpan(0, vorbis.Decoded * channels);
            for (var i = 0; i < samples.Length; i += channels) {
                for (var channel = 0; channel < channels; channel++) {
                    var value = filters[channel].Process(samples[i + channel] / 32768d);
                    energy += value * value;
                }

                if (++frames == framesPerStep) {
                    steps.Add(energy / framesPerStep);
                    energy = 0d;
                    frames = 0;
                }
            }
        }

        var blocks = new List<double>(steps.Count);
        for (var i = StepsPerBlock; i <= steps.Count; i++) {
            var sum = 0d;
            for (var step = i - StepsPerBlock; step < i; step++) {
                sum += steps[step];
            }
            blocks.Add(sum / StepsPerBlock);
        }
        return blocks;
    }

    private static double GetLoudness(List<double> blocks) {
        var average = GetAverage(blocks, SilenceLufs);
        return ToLufs(GetAverage(blocks, Math.Max(SilenceLufs, ToLufs(average) + QuietPartsLu)));
    }

    private static double GetAverage(List<double> blocks, double minLufs) {
        var sum = 0d;
        var count = 0;
        foreach (var energy in blocks) {
            if (ToLufs(energy) > minLufs) {
                sum += energy;
                count++;
            }
        }
        return count == 0 ? 0d : sum / count;
    }

    private static double ToLufs(double energy) => -0.691d + 10d * Math.Log10(energy);

    /// <summary> Ears are less sensitive to bass and more to treble </summary>
    private struct WeightingFilter {

        private Biquad _treble;
        private Biquad _bass;

        public WeightingFilter(int sampleRate) {
            var k = Math.Tan(Math.PI * 1681.974450955533d / sampleRate);
            var q = 0.7071752369554196d;
            var high = Math.Pow(10d, 3.999843853973347d / 20d);
            var mid = Math.Pow(high, 0.4996667741545416d);
            var a0 = 1d + k / q + k * k;
            _treble = new Biquad(
                (high + mid * k / q + k * k) / a0,
                2d * (k * k - high) / a0,
                (high - mid * k / q + k * k) / a0,
                2d * (k * k - 1d) / a0,
                (1d - k / q + k * k) / a0);

            k = Math.Tan(Math.PI * 38.13547087602444d / sampleRate);
            q = 0.5003270373238773d;
            a0 = 1d + k / q + k * k;
            _bass = new Biquad(1d, -2d, 1d, 2d * (k * k - 1d) / a0, (1d - k / q + k * k) / a0);
        }

        public double Process(double value) => _bass.Process(_treble.Process(value));
    }

    private struct Biquad(double b0, double b1, double b2, double a1, double a2) {

        private double _z1;
        private double _z2;

        public double Process(double value) {
            var result = b0 * value + _z1;
            _z1 = b1 * value - a1 * result + _z2;
            _z2 = b2 * value - a2 * result;
            return result;
        }
    }
}
