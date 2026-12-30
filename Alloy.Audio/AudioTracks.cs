using Alloy.Audio.Utils;
using OpenTK.Audio.OpenAL;

namespace Alloy.Audio;

internal abstract class Track : IPoolable {
    
    protected int Source;
    
    protected double StopTime;
    protected float Volume = 1f;
    protected float LastVolume = -1f;
    protected float NormalGain = 1f;

    private float _fadeFrom;
    private float _fadeTo;
    private double _fadeStart;
    private double _fadeDuration;
    
    public void Play() => AL.SourcePlay(Source);

    public abstract bool Update(double time, float channelVolume);

    public void Stop(double time) => StopTime = time;

    public void SetFadeState(FadeState state, double time) {
        _fadeFrom = GetFadeGain(time);
        _fadeTo = state.Fade == AudioFade.In ? 1f : 0f;
        _fadeStart = time;
        _fadeDuration = state.DurationMs;
    }

    private float GetFadeGain(double time) {
        if (_fadeDuration <= 0d) {
            return _fadeTo;
        }

        var progress = Math.Clamp((time - _fadeStart) / _fadeDuration, 0d, 1d);
        return float.Lerp(_fadeFrom, _fadeTo, (float)progress);
    }

    public void UpdateGain(double time, float channelVolume) {
        var volume = Volume * NormalGain * channelVolume * GetFadeGain(time);
        if (!volume.Equals(LastVolume)) {
            LastVolume = volume;
            AL.Sourcef(Source, SourcePNameF.Gain, volume);
        }
    }
    
    public void SetVolume(float volume) => Volume = volume;

    public virtual void Clear() {
        StopTime = -1d;
        Volume = 1f;
        LastVolume = -1f;
        NormalGain = 1f;
        _fadeTo = 0f;
        _fadeDuration = 0d;
    }
}

internal class StaticTrack : Track {

    private StaticBuffer _buffer;

    public StaticTrack() : base() { }
    
    public void Setup(int source, StaticBuffer buffer, AudioState state) {
        Source = source;
        _buffer = buffer;
        _buffer.ActiveCount++;
        AL.Sourcei(Source, SourcePNameI.Buffer, _buffer.Id);
        AL.Sourcei(Source, SourcePNameI.Looping, (int)state);
    }

    public override bool Update(double time, float channelVolume) {
        if (StopTime > 0 && time > StopTime) {
            return false;
        }

        UpdateGain(time, channelVolume);
        
        var state = (SourceState)AL.GetSourcei(Source, SourceGetPNameI.SourceState);
        if (state == SourceState.Stopped) {
            return false;
        }
        
        return true;
    }

    public override void Clear() {
        AL.SourceStop(Source);
        AL.Sourcei(Source, SourcePNameI.Buffer, 0);
        AL.Sourcei(Source, SourcePNameI.Looping, 0);
        
        _buffer.ActiveCount--;
        _buffer = null;
        
        Pools.Sources.Push(Source);
        base.Clear();
    }
}

internal class StreamTrack : Track {
    
    private const int NumBuffers = 4;
    private const float UnknownGain = 0.6f; // about right for most songs, until it's measured
    private const float GainStep = 0.005f; // per update, slow enough to not be noticed
    private readonly int[] _buffers = new int[4];
    
    private StreamBuffer _stream;
    private int _bytesPerFrame;
    private Format _format;
    private bool _loop;

    public StreamTrack() {
        AL.GenBuffers(4, _buffers);
    }

    public void DeleteBuffers() => AL.DeleteBuffers(NumBuffers, _buffers);
    
    public void Setup(int source, StreamBuffer stream, AudioState state) {
        Source = source;
        _stream = stream;
        _loop = state == AudioState.Loop;
        NormalGain = _stream.NormalGain.IsCompletedSuccessfully ? _stream.NormalGain.Result : UnknownGain;
        
        _bytesPerFrame = _stream.Vorbis.Channels * sizeof(short);
        _format = InternalUtils.GetChannelFormat(_stream.Vorbis.Channels);
        
        _stream.Vorbis.Restart(); // cached ones are still where their last track stopped
        foreach (var buffer in _buffers) {
            QueueBuffer(buffer);
        }
    }
    
    public override bool Update(double time, float channelVolume) {
        if (StopTime > 0 && time > StopTime) {
            return false;
        }
        
        if (_stream.NormalGain.IsCompletedSuccessfully) {
            NormalGain += Math.Clamp(_stream.NormalGain.Result - NormalGain, -GainStep, GainStep);
        }
        UpdateGain(time, channelVolume);
        
        var state = (SourceState)AL.GetSourcei(Source, SourceGetPNameI.SourceState);
        if (state == SourceState.Stopped) {
            return false;
        }
        
        FillBuffers();
        
        return true;
    }
    
    public override void Clear() {
        AL.SourceStop(Source);
        AL.Sourcei(Source, SourcePNameI.Buffer, 0);
        
        Pools.Sources.Push(Source);
        base.Clear();
    }

    public StreamBuffer ClearVorbis() {
        var buffer = _stream;
        _stream = null;
        return buffer;
    }
    
    private void FillBuffers() {
        AL.GetSourcei(Source, SourceGetPNameI.BuffersProcessed, out var processed);

        while (processed-- > 0) {
            var buffer = 0;
            AL.SourceUnqueueBuffers(Source, 1, ref buffer);
            QueueBuffer(buffer);
        }
    }

    private void QueueBuffer(int buffer) {
        _stream.Vorbis.SubmitBuffer();

        if (_stream.Vorbis.Decoded == 0 && _loop) {
            _stream.Vorbis.Restart();
            _stream.Vorbis.SubmitBuffer();
        }

        if (_stream.Vorbis.Decoded == 0) {
            return;
        }

        AL.BufferData(buffer, _format, ref _stream.Vorbis.SongBuffer[0], _stream.Vorbis.Decoded * _bytesPerFrame, _stream.Vorbis.SampleRate);
        AL.SourceQueueBuffers(Source, 1, ref buffer);
    }
}