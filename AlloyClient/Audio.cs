using Alloy.Audio;
using Microsoft.Extensions.Logging;

namespace AlloyClient;

public static class Audio {

    public static SingleTrackChannel MusicChannel { get; private set; }
    public static SfxChannel SfxChannel { get; private set; }
    public static string[] Devices => _audioEngine.Devices;

    private static AudioEngine _audioEngine;

    public static void Init(ILoggerFactory logFactory, string localPath) {
        _audioEngine = new AudioEngine(logFactory, localPath);
        MusicChannel = _audioEngine.CreateSingleTrackChannel();
        SfxChannel = _audioEngine.CreateSfxChannel();
    }

    public static void Start() => _audioEngine.Start(Settings.AudioDevice);

    public static void Stop() => _audioEngine.StopAndDispose();

    public static void SetDevice(string name) => _audioEngine.SetDevice(name);

    public static void SetMasterVolume(float volume) => _audioEngine.SetMasterVolume(volume);

    public static void ClearCache() => _audioEngine.ClearCache();
}