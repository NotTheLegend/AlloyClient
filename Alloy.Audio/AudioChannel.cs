using System.Diagnostics;

namespace Alloy.Audio;

public abstract class AudioChannel {
    
    public const double DefaultDelayMs = 1000d / 15;

    public double MiniumRepeatDelayMs { get; set => field = Math.Max(value, 0d); } = DefaultDelayMs;
    
    public bool WaitForDevice { get; set; }
    
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private readonly Dictionary<string, double> _lastPlayed = [];

    private int _trackIdGenerator = 1;
    private InternalAudioEngine _audioEngine;
    private int _channelId;

    internal void Register(InternalAudioEngine audioEngine, int channelId) {
        if (_channelId > 0) {
            throw new Exception("Audio channel was already registered");
        }
        
        _audioEngine = audioEngine;
        _channelId = channelId;
    }

    public void SetVolume(float volume) => _audioEngine.EnqueueCommand(EngineCommand.CreateChannelVolume(_channelId, Math.Clamp(volume, 0f, 1f)));

    public AudioTrack PlayTrack(string name, AudioMode mode, AudioState state, FadeState fade = default, float volume = 1f) {
        var time = _stopwatch.Elapsed.TotalMilliseconds;
        if (_lastPlayed.TryGetValue(name, out var lastPlayed) && lastPlayed + MiniumRepeatDelayMs > time) {
            return default;
        }

        var id = _trackIdGenerator++;
        _lastPlayed[name] = time;
        _audioEngine.EnqueueCommand(EngineCommand.CreatePlay(name, _channelId, id, mode, state, fade, Math.Clamp(volume, 0f, 1f), WaitForDevice));
        return new AudioTrack(_audioEngine, _channelId, id);
    }
}

public class SingleTrackChannel : AudioChannel {

    private AudioTrack _currentTrack;

    public SingleTrackChannel() {
        MiniumRepeatDelayMs = 0d; // a refused song would leave the channel silent
        WaitForDevice = true;
    }
    
    public void Play(string name) {
        _currentTrack.Stop();
        _currentTrack = PlayTrack(name, AudioMode.Stream, AudioState.Loop);
    }

    public void FadeTo(string name, float durationSeconds) => FadeTo(name, durationSeconds, durationSeconds);

    public void FadeTo(string name, float fadeOutDurationSeconds, float fadeInDurationSeconds) {
        _currentTrack.FadeOut(fadeOutDurationSeconds * 1000d);
        _currentTrack = PlayTrack(name, AudioMode.Stream, AudioState.Loop, FadeState.In(fadeInDurationSeconds * 1000d));
    }
}

public class SfxChannel : AudioChannel {

    public AudioTrack Play(string name, float volume = 1f) => PlayTrack(name, AudioMode.Static, AudioState.FireAndForget, volume: volume);
}

