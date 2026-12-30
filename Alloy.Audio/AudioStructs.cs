using System.Runtime.InteropServices;
using StbVorbisSharp;

namespace Alloy.Audio;

public readonly struct AudioTrack {

    private readonly InternalAudioEngine _audioEngine;
    private readonly int _channelId;
    private readonly int _trackId;

    internal AudioTrack(InternalAudioEngine audioEngine, int channelId, int trackId) {
        _audioEngine = audioEngine;
        _channelId = channelId;
        _trackId = trackId;
    }

    public void SetVolume(float volume) => _audioEngine?.EnqueueCommand(EngineCommand.CreateTrackVolume(_channelId, _trackId, Math.Clamp(volume, 0f, 1f)));

    public void SetFade(FadeState fade) => _audioEngine?.EnqueueCommand(EngineCommand.CreateFade(_channelId, _trackId, fade));

    public void FadeOut(double durationMs) {
        SetFade(FadeState.Out(durationMs));
        StopIn(durationMs);
    }

    public void Stop() => StopIn(0d);

    public void StopIn(double durationMs) => _audioEngine?.EnqueueCommand(EngineCommand.CreateStop(_channelId, _trackId, durationMs));
}

public readonly record struct FadeState(AudioFade Fade, double DurationMs) {
    public static FadeState Out(double durationMs) => new FadeState(AudioFade.Out, durationMs);
    
    public static FadeState In(double durationMs) => new FadeState(AudioFade.In, durationMs);
}

internal struct EngineCommand {
    public AudioAll Type;
    public string FilePath;
    public string Device;
    public FadeState Fade;
    public int ChannelId;
    public int TrackId;
    public float Volume;
    public double DurationMs;
    public AudioMode Mode;
    public AudioState State;
    public bool WaitForDevice;

    internal readonly bool IsSameTrack(EngineCommand other) => ChannelId == other.ChannelId && TrackId == other.TrackId;
    
    internal static EngineCommand CreateDevice(string device) {
        return new EngineCommand {
            Type = AudioAll.Device,
            Device = device
        };
    }

    internal static EngineCommand CreateClearCache() {
        return new EngineCommand {
            Type = AudioAll.ClearCache
        };
    }

    internal static EngineCommand CreateMasterVolume(float volume) {
        return new EngineCommand {
            Type = AudioAll.GainMaster,
            Volume = volume
        };
    }

    internal static EngineCommand CreateChannelVolume(int channelId, float volume) {
        return new EngineCommand {
            Type = AudioAll.GainChannel,
            ChannelId = channelId,
            Volume = volume
        };
    }

    internal static EngineCommand CreateTrackVolume(int channelId, int trackId, float volume) {
        return new EngineCommand {
            Type = AudioAll.GainTrack,
            ChannelId = channelId,
            TrackId = trackId,
            Volume = volume
        };
    }

    internal static EngineCommand CreatePlay(string name, int channelId, int trackId, AudioMode mode, AudioState state, FadeState fade, float volume, bool waitForDevice) {
        return new EngineCommand {
            Type = AudioAll.Play,
            ChannelId = channelId,
            TrackId = trackId,
            FilePath = name,
            Mode = mode,
            State = state,
            Fade = fade,
            Volume = volume,
            WaitForDevice = waitForDevice
        };
    }

    internal static EngineCommand CreateStop(int channelId, int trackId, double durationMs) {
        return new EngineCommand {
            Type = AudioAll.Stop,
            ChannelId = channelId,
            TrackId = trackId,
            DurationMs = durationMs
        };
    }

    internal static EngineCommand CreateFade(int channelId, int trackId, FadeState fade) {
        return new EngineCommand {
            Type = AudioAll.Fade,
            Fade = fade,
            ChannelId = channelId,
            TrackId = trackId,
        };
    }
}

[StructLayout(LayoutKind.Explicit)]
internal readonly struct TrackLookup(int channelId, int trackId) {
    [FieldOffset(0)] public readonly long Id;
    [FieldOffset(0)] public readonly int ChannelId = channelId;
    [FieldOffset(4)] public readonly int TrackId = trackId;
}

internal class StaticBuffer(int id) {
    public readonly int Id = id;
    public int ActiveCount;
}

internal class StreamBuffer(string filePath, Vorbis vorbis, Task<float> normalGain) {
    public readonly string FilePath = filePath;
    public readonly Vorbis Vorbis = vorbis;
    public readonly Task<float> NormalGain = normalGain; // makes every song equally loud, takes a moment to measure
}