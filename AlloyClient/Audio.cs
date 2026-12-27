using Alloy.Audio;
using Microsoft.Extensions.Logging;

namespace AlloyClient;

public static class Audio {

    public static SingleTrackChannel MusicChannel { get; private set; }
    public static SfxChannel SfxChannel { get; private set; }
    public static SfxChannel WeaponChannel { get; private set; }
    public static string[] Devices => _audioEngine.Devices;

    private static AudioEngine _audioEngine;

    public static void Init(ILoggerFactory logFactory, string localPath) {
        _audioEngine = new AudioEngine(logFactory, localPath);
        MusicChannel = _audioEngine.CreateSingleTrackChannel();
        SfxChannel = _audioEngine.CreateSfxChannel();
        WeaponChannel = _audioEngine.CreateSfxChannel();
    }

    public static void Start() => _audioEngine.Start(Settings.AudioDevice);

    public static void Stop() => _audioEngine.StopAndDispose();

    public static void SetDevice(string name) => _audioEngine.SetDevice(name);

    public static void SetMasterVolume(float volume) => _audioEngine.SetMasterVolume(volume);

    public static void ClearCache() => _audioEngine.ClearCache();

    /// <param name="name"> The file in Sound/Effects without its extension, same as in the XMLs </param>
    public static void PlayEffect(string name) => Play(SfxChannel, name);

    /// <summary> These have their own volume </summary>
    public static void PlayWeaponEffect(string name) => Play(WeaponChannel, name);

    private static void Play(SfxChannel channel, string name) {
        if (!string.IsNullOrWhiteSpace(name)) {
            channel.Play($"Effects/{name}.ogg");
        }
    }
}