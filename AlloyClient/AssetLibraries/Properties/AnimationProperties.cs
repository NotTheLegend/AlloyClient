using System.Linq;
using System.Xml.Linq;
using AlloyClient.Assets;

namespace AlloyClient.AssetLibraries.Properties;

/// <summary> Textures an object goes through, from its Animation elements. Not the same as AnimatedTexture, which is for characters </summary>
public sealed class AnimationProperties {
    private const int MaxStartDelay = 200; // so the ones that aren't synced don't all do the same

    public readonly struct Frame(XElement xml) {
        public readonly double Duration = xml.GetAttribute("time", 0f) * 1000d;
        public readonly TextureData Texture = new(xml);
    }

    public readonly Frame[] Frames;
    public readonly double Duration; // of all the frames
    public readonly float Chance; // each time it could start
    
    private readonly double _period;
    private readonly double _periodJitter;
    private readonly bool _isSynced; // every object with it shows the same frame

    public AnimationProperties(XElement xml) {
        Frames = xml.Elements("Frame").Select(frame => new Frame(frame)).ToArray();
        Duration = Frames.Sum(frame => frame.Duration);
        Chance = xml.GetAttribute("prob", 1f);

        _period = xml.GetAttribute("period", 0f) * 1000d;
        _periodJitter = xml.GetAttribute("periodJitter", 0f) * 1000d;
        _isSynced = xml.GetAttribute("sync", false) && _period > 0;
    }

    private double GetPeriod() => _period + (Random.Shared.NextDouble() * 2 - 1) * _periodJitter;

    public double GetFirstStart(double time) => _isSynced ? Math.Floor(time / _period) * _period : time + GetPeriod() + Random.Shared.NextDouble() * MaxStartDelay;

    public double GetNextStart(double time) => _isSynced ? (Math.Floor(time / _period) + 1) * _period : time + GetPeriod();
}
