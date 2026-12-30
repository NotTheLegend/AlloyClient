using System.Diagnostics;
using Alloy.Audio.Utils;
using Alloy.Common;
using Microsoft.Extensions.Logging;
using OpenTK.Audio.OpenAL;
using OpenTK.Audio.OpenAL.ALC;
using GetPNameIV = OpenTK.Audio.OpenAL.ALC.GetPNameIV;
using StbVorbisSharp;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Alloy.Audio;

public class AudioEngine {
    
    public readonly bool IsOpenAlSoft;

    private readonly ILogger _log;

    private readonly InternalAudioEngine _audioEngine;
    private readonly Thread _audioThread;
    private readonly CancellationTokenSource _cancelToken = new();

    private int _channelIdGenerator = 1;

    public AudioEngine(ILoggerFactory logFactory, string localPath) {
        OpenALLibraryNameContainer.OverridePath = InternalUtils.GetAudioBinaryPath();
        IsOpenAlSoft = ALC.IsExtensionPresent(ALCDevice.Null, "ALC_SOFT_reopen_device");
        
        _log = logFactory.CreateLogger("Alloy.Audio.Engine");
        _audioEngine = new InternalAudioEngine(_log, localPath, IsOpenAlSoft, _cancelToken.Token);
        _audioThread = new Thread(_audioEngine.Run) {
            IsBackground = true,
            Name = "Alloy.Audio.Engine",
            Priority = ThreadPriority.Normal
        };
    }
    
    public void Start(string device = "") {
        _audioThread.Start(device);
    }
    
    public void StopAndDispose() {
        _audioEngine.Stop(_cancelToken);
        if (!_audioThread.Join(TimeSpan.FromSeconds(0.5f))) {
            _log.LogError("Audio thread failed to stop!");
        }
        _cancelToken.Dispose();
    }
    
    public string[] Devices => _audioEngine.Devices;
    
    public void SetDevice(string device) => _audioEngine.EnqueueCommand(EngineCommand.CreateDevice(device));

    public void RegisterChannel(AudioChannel channel) {
        channel.Register(_audioEngine, _channelIdGenerator++);
    }

    public SingleTrackChannel CreateSingleTrackChannel() {
        var channel = new SingleTrackChannel();
        channel.Register(_audioEngine, _channelIdGenerator++);
        return channel;
    }
    
    public SfxChannel CreateSfxChannel() {
        var channel = new SfxChannel();
        channel.Register(_audioEngine, _channelIdGenerator++);
        return channel;
    }

    public void SetMasterVolume(float volume) => _audioEngine.EnqueueCommand(EngineCommand.CreateMasterVolume(Math.Clamp(volume, 0f, 1f)));

    public void ClearCache() => _audioEngine.EnqueueCommand(EngineCommand.CreateClearCache());
}

internal class InternalAudioEngine {

    private const double DeviceCheckMs = 1000d;
    private const EnableCap StopSourcesOnDisconnect = (EnableCap)0x19AB; // OpenTK doesn't have it

    public volatile string[] Devices = [];

    private readonly ILogger _log;
    private readonly string _localContentPath;
    private readonly bool _isOpenAlSoft;
    
    private readonly CancellationToken _cancelToken;
    private readonly Lock _commandLock = new();
    private readonly Queue<EngineCommand> _commandQueue = [];
    private readonly List<EngineCommand> _waitingCommands = [];
    
    private ALCDevice _currentDevice = ALCDevice.Null;
    private ALCContext _currentContext = ALCContext.Null;
    private string _device;
    private string _nextDevice;
    private bool _isUnplugged;
    private bool _canDisconnect;
    private double _nextDeviceCheck;
    private float _masterVolume = 1f;

    private readonly Dictionary<int, float> _channelVolumes = [];
    private readonly Dictionary<TrackLookup, Track> _tracks = [];
    private readonly Dictionary<string, StaticBuffer> _staticBuffers = [];
    private readonly Dictionary<string, StreamBuffer> _vorbisBuffer = [];
    private readonly Dictionary<string, Task<float>> _normalGains = []; // kept when the cache is cleared, they're slow to measure
    private readonly HashSet<string> _unplayable = []; // only tried and logged once

    public InternalAudioEngine(ILogger log, string localContentPath, bool isOpenAlSoft, CancellationToken cancelToken) {
        _log = log;
        _localContentPath = localContentPath;
        _isOpenAlSoft = isOpenAlSoft;
        _cancelToken = cancelToken;
    }
    
    public void EnqueueCommand(EngineCommand command) {
        using var _ = _commandLock.EnterScope();
        _commandQueue.Enqueue(command);
    }

    public void Stop(CancellationTokenSource token) {
        using var _ = _commandLock.EnterScope();
        token.Cancel();
    }

    public void Run(object device) {
        _nextDevice = (string)device;
        
        var stopwatch = Stopwatch.StartNew();
        var totalMs = 0d;
        
        Thread.Sleep(16);

        while (!_cancelToken.IsCancellationRequested) {
            totalMs += stopwatch.Elapsed.TotalMilliseconds;
            stopwatch.Restart();
            
            if (_nextDevice != null) { // outside of the command lock, opening a device can take a while
                if (!ChangeDevice(_nextDevice)) {
                    _log.LogWarning($"Failed to open audio device [{_nextDevice}]");
                }
                _nextDevice = null;
            } else if (totalMs > _nextDeviceCheck) {
                CheckDevice();
                _nextDeviceCheck = totalMs + DeviceCheckMs;
            }

            HandleCommands(totalMs);
            Tick(totalMs);
            
            Thread.Sleep(16);
        }
        
        CloseDevice();
        ClearCache();
    }

    private bool IsConnected() => _currentDevice != ALCDevice.Null && (!_canDisconnect || ALC.GetInteger(_currentDevice, GetPNameIV.Connected) != 0);

    private void CheckDevice() {
        var devices = ALC.GetAllDevices().Select(InternalUtils.TrimDeviceName).ToArray();
        if (!devices.SequenceEqual(Devices)) {
            Devices = devices;
        }

        var isPluggedIn = _isUnplugged && devices.Contains(_device);
        if (IsConnected() && !isPluggedIn) {
            return;
        }

        ChangeDevice(_device);
        if (IsConnected()) {
            _log.LogInformation($"Moved audio to {(_isUnplugged || _device == "" ? "the default device" : $"[{_device}]")}");
        }
    }

    private bool ChangeDevice(string name) {
        _device = name;
        _isUnplugged = !InternalUtils.TryGetFullDeviceName(name, out var fullName);

        if (!_isUnplugged && OpenDevice(fullName)) {
            return true;
        }

        if (!IsConnected()) {
            OpenDevice("");
        }
        return false;
    }

    private bool OpenDevice(string fullName) {
        var name = fullName == "" ? null : fullName; // null opens the system's default

        if (_isOpenAlSoft && _currentDevice != ALCDevice.Null) {
            ALC.SOFT.DevicePauseSOFT(_currentDevice); // streams could run out of buffers while it opens
            var isOpen = ALC.SOFT.ReopenDeviceSOFT(_currentDevice, name!, []);
            ALC.SOFT.DeviceResumeSOFT(_currentDevice);
            return isOpen && IsConnected();
        }

        var device = ALC.OpenDevice(name!);
        if (device == ALCDevice.Null) {
            return false;
        }

        var context = ALC.CreateContext(device, []);
        if (context == ALCContext.Null) {
            ALC.CloseDevice(device);
            return false;
        }

        CloseDevice();

        _currentDevice = device;
        _currentContext = context;
        _canDisconnect = ALC.IsExtensionPresent(_currentDevice, "ALC_EXT_disconnect");
        ALC.MakeContextCurrent(_currentContext);
        AL.Listenerf(ListenerPNameF.Gain, _masterVolume);
        if (_isOpenAlSoft) {
            AL.Disable(StopSourcesOnDisconnect);
        }

        for (var i = 0; i < Pools.Sources.Capacity; i++) {
            Pools.Sources.Push(AL.GenSource());
        }

        return true;
    }

    private void CloseDevice() {
        if (_currentDevice == ALCDevice.Null) {
            return;
        }

        foreach (var (key, track) in _tracks) {
            RemoveTrack(key, track);
        }

        while (Pools.StreamTracks.TryPop(out var track)) {
            track.DeleteBuffers();
        }

        foreach (var buffer in _staticBuffers.Values) {
            AL.DeleteBuffer(buffer.Id);
        }
        _staticBuffers.Clear();

        while (Pools.Sources.TryPop(out var source)) {
            AL.DeleteSource(source);
        }

        ALC.MakeContextCurrent(ALCContext.Null);
        ALC.DestroyContext(_currentContext);
        ALC.CloseDevice(_currentDevice);
    }

    private void HandleCommands(double time) {
        using var _ = _commandLock.EnterScope();

        var hasDevice = _currentDevice != ALCDevice.Null;
        if (hasDevice) {
            foreach (var command in _waitingCommands) {
                HandleCommand(command, time);
            }
            _waitingCommands.Clear();
        }

        while (_commandQueue.TryDequeue(out var command)) {
            if (hasDevice || command.TrackId == 0) {
                HandleCommand(command, time);
            } else {
                KeepCommand(command);
            }
        }
    }

    private void HandleCommand(EngineCommand command, double time) {
        switch (command.Type) {
            case AudioAll.GainMaster: AL.Listenerf(ListenerPNameF.Gain, _masterVolume = InternalUtils.GetLogVolume(command.Volume)); break;
            case AudioAll.GainChannel: _channelVolumes[command.ChannelId] = InternalUtils.GetLogVolume(command.Volume); break;
            case AudioAll.GainTrack: _tracks.GetValueOrDefault(new TrackLookup(command.ChannelId, command.TrackId))?.SetVolume(InternalUtils.GetLogVolume(command.Volume)); break;
            case AudioAll.Play: AddTrack(command, time); break;
            case AudioAll.Stop: _tracks.GetValueOrDefault(new TrackLookup(command.ChannelId, command.TrackId))?.Stop(time + command.DurationMs); break;
            case AudioAll.Fade: _tracks.GetValueOrDefault(new TrackLookup(command.ChannelId, command.TrackId))?.SetFadeState(command.Fade, time); break;
            case AudioAll.ClearCache: ClearCache(); break;
            case AudioAll.Device: _nextDevice = command.Device; break;
            default: throw new ArgumentOutOfRangeException(nameof(command), command.Type, "Not a valid engine command"); 
        }
    }
    private void KeepCommand(EngineCommand command) {
        if (command.Type == AudioAll.Stop) {
            _waitingCommands.RemoveAll(command.IsSameTrack);
        } else if (command.WaitForDevice || _waitingCommands.Exists(command.IsSameTrack)) {
            _waitingCommands.Add(command);
        }
    }

    private void Tick(double time) {
        foreach (var (key, track) in _tracks) {
            _channelVolumes.TryGetValue(key.ChannelId, out var channelVolume);
            if (!track.Update(time, channelVolume)) {
                RemoveTrack(key, track);
            }
        }
    }

    private void RemoveTrack(TrackLookup key, Track track) {
        track.Clear();
        switch (track) {
            case StreamTrack streamTrack: {
                var vorbis = streamTrack.ClearVorbis();

                if (!_vorbisBuffer.TryAdd(vorbis.FilePath, vorbis)) {
                    vorbis.Vorbis.Dispose();
                }
            
                Pools.StreamTracks.Push(streamTrack);
                break;
            }
            case StaticTrack staticTrack:
                Pools.StaticTracks.Push(staticTrack);
                break;
        }

        _tracks.Remove(key);
    }

    private void AddTrack(EngineCommand command, double time) {
        if (!command.WaitForDevice && !IsConnected()) {
            return;
        }

        if (!Pools.Sources.TryPop(out var source)) {
            _log.Log(LogLevel.Information, $"Failed to play [{command.FilePath}], no available sources");
            return;
        }
        
        if (_unplayable.Contains(command.FilePath) || !TryLoad(command.FilePath, command.Mode)) {
            _unplayable.Add(command.FilePath);
            Pools.Sources.Push(source);
            return;
        }

        Track track;

        switch (command.Mode) {
            case AudioMode.Stream:
                track = CreateStreamTrack(command, source);
                break;
            case AudioMode.Static:
                track = CreateStaticTrack(command, source);
                break;
            default: throw new ArgumentOutOfRangeException(nameof(command.Mode), command.Mode, "Not a valid track mode"); 
        }

        track.SetFadeState(command.Fade, time);
        track.SetVolume(InternalUtils.GetLogVolume(command.Volume));
        track.UpdateGain(time, _channelVolumes.GetValueOrDefault(command.ChannelId)); // sources keep the gain of their last track
        track.Play();

        _tracks[new TrackLookup(command.ChannelId, command.TrackId)] = track;
    }

    private bool TryLoad(string filePath, AudioMode mode) {
        if (mode == AudioMode.Static ? _staticBuffers.ContainsKey(filePath) : _vorbisBuffer.ContainsKey(filePath)) {
            return true;
        }

        var path = Path.CombineAlt(_localContentPath, filePath);
        if (!File.Exists(path)) {
            _log.LogWarning($"Failed to find song at {path}");
            return false;
        }

        try {
            var fileData = File.ReadAllBytes(path);
            if (!OggUtils.IsPlayableVorbis(fileData)) {
                _log.LogWarning($"Failed to play {path}, not a mono or stereo Ogg Vorbis file");
                return false;
            }
            if (!OggUtils.IsIntact(fileData)) {
                _log.LogWarning($"Failed to play {path}, it's damaged");
                return false;
            }

            if (mode == AudioMode.Static) {
                _staticBuffers[filePath] = LoadStaticBuffer(fileData);
            } else {
                var pinnedData = GC.AllocateUninitializedArray<byte>(fileData.Length, true); // the decoder keeps a pointer to it
                fileData.CopyTo(pinnedData, 0);
                _vorbisBuffer[filePath] = new StreamBuffer(filePath, Vorbis.FromMemory(pinnedData), GetNormalGain(filePath, pinnedData));
            }
            return true;
        } catch (Exception e) { // the decoder throws when it can't read something
            _log.LogWarning($"Failed to load {path}, {e.Message}");
            return false;
        }
    }

    private Task<float> GetNormalGain(string filePath, byte[] pinnedData) {
        if (!_normalGains.TryGetValue(filePath, out var gain)) {
            _normalGains[filePath] = gain = Task.Run(() => {
                try {
                    return LoudnessMeter.MeasureGain(pinnedData);
                } catch (Exception e) {
                    _log.LogWarning($"Failed to measure the volume of {filePath}, {e.Message}");
                    return 1f;
                }
            });
        }
        return gain;
    }

    private static StaticBuffer LoadStaticBuffer(byte[] fileData) {
        var data = StbVorbis.decode_vorbis_from_memory(fileData, out var sampleRate, out var channels);
        if (data.Length == 0) {
            throw new InvalidDataException("No sound in it");
        }

        AL.GenBuffer(out var id);
        AL.BufferData(id, InternalUtils.GetChannelFormat(channels), ref data[0], data.Length * sizeof(short), sampleRate);
        return new StaticBuffer(id);
    }

    private StaticTrack CreateStaticTrack(EngineCommand command, int source) {
        Pools.StaticTracks.Pop(out var track);
        track.Setup(source, _staticBuffers[command.FilePath], command.State);
        return track;
    }

    private StreamTrack CreateStreamTrack(EngineCommand command, int source) {
        Pools.StreamTracks.Pop(out var track);
        _vorbisBuffer.Remove(command.FilePath, out var vorbis); // it can only be used by one track at a time
        track.Setup(source, vorbis, command.State);
        return track;
    }

    private void ClearCache() {
        foreach (var (key, buffer) in _staticBuffers) {
            if (buffer.ActiveCount > 0) {
                continue;
            }

            AL.DeleteBuffer(buffer.Id);
            _staticBuffers.Remove(key);
        }

        foreach (var (key, buffer) in _vorbisBuffer) {
            buffer.Vorbis.Dispose();
        }
        _vorbisBuffer.Clear();
        _unplayable.Clear();
    }
}