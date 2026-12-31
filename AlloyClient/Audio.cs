using System.Collections.Generic;
using System.IO;
using Alloy.Audio;
using Microsoft.Extensions.Logging;

namespace AlloyClient;

public static class Audio {

    public static SingleTrackChannel MusicChannel { get; private set; }
    public static SfxChannel SfxChannel { get; private set; }
    public static SfxChannel WeaponChannel { get; private set; }
    public static string[] Devices => _audioEngine.Devices;

    private const string DefaultMusic = "sorc";
    private const double EffectGap = 50; // between two of the same, in milliseconds

    private static AudioEngine _audioEngine;
    private static string _localPath;
    private static string _music;
    private static readonly Dictionary<string, double> LastEffects = [];

    public static void Init(ILoggerFactory logFactory, string localPath) {
        _localPath = localPath;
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

    /// <summary> Fades to another song, without starting over if it's the same one </summary>
    /// <param name="name"> The file in Sound/Music without its extension. The one from the menus if it isn't there </param>
    public static void PlayMusic(string name = DefaultMusic) {
        if (string.IsNullOrWhiteSpace(name) || !File.Exists(Path.Combine(_localPath, "Music", $"{name}.ogg"))) {
            name = DefaultMusic;
        }

        if (name == _music) {
            return;
        }

        _music = name;
        MusicChannel.FadeTo($"Music/{name}.ogg", 2f);
    }

    /// <param name="name"> The file in Sound/Effects without its extension, same as in the XMLs </param>
    public static void PlayEffect(string name) {
        if (string.IsNullOrWhiteSpace(name)) {
            return;
        }

        // Poisons and other area damage hit a lot of enemies at once, together they're just louder
        var now = Main.GetTime();
        if (LastEffects.TryGetValue(name, out var last) && now - last < EffectGap) {
            return;
        }

        LastEffects[name] = now;
        Play(SfxChannel, name);
    }

    /// <summary> These have their own volume </summary>
    public static void PlayWeaponEffect(string name) => Play(WeaponChannel, name);

    private static void Play(SfxChannel channel, string name) {
        if (!string.IsNullOrWhiteSpace(name)) {
            channel.Play($"Effects/{name}.ogg");
        }
    }
}