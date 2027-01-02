using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Assets;

namespace AlloyClient.Game.Objects.Components;

/// <summary> Plays the <see cref="AnimationProperties"/>s of an object, one at a time </summary>
public sealed class FrameAnimator(AnimationProperties[] animations, AtlasData defaultTexture) {

    private readonly AtlasData _defaultTexture = defaultTexture;
    private double[] _nextStarts; // of each animation, null until the first update

    private AnimationProperties _running;
    private int _frame;
    private double _frameStart;

    /// <summary> What it shows now, the default texture when no animation is running </summary>
    public AtlasData Texture { get; private set; } = defaultTexture;

    /// <returns> True when the texture isn't the same one anymore </returns>
    public bool Update(double time) {
        _nextStarts ??= Array.ConvertAll(animations, animation => animation.GetFirstStart(time));

        var running = _running;
        var frame = _frame;
        var frameStart = _frameStart;
        if (_running != null) {
            SkipDoneFrames(time);
        }

        if (_running == null) {
            Start(time);
        }

        if (_running == running && _frame == frame && _frameStart == frameStart) {
            return false;
        }

        var previous = Texture;
        Texture = GetFrameTexture();
        return !Texture.Equals(previous);
    }

    private void Start(double time) {
        for (var i = 0; i < animations.Length; i++) {
            var start = _nextStarts[i];
            if (time <= start) {
                continue;
            }

            var animation = animations[i];
            _nextStarts[i] = animation.GetNextStart(time);
            if (animation.Frames.Length == 0 || animation.Chance < 1 && Random.Shared.NextSingle() > animation.Chance) {
                continue;
            }

            _running = animation;
            _frame = 0;
            _frameStart = time - start < animation.Duration ? start : time; // the start can be long gone, like for the ones without a period
            SkipDoneFrames(time);
            return;
        }
    }

    private void SkipDoneFrames(double time) {
        while (time - _frameStart > _running.Frames[_frame].Duration) {
            if (_frame == _running.Frames.Length - 1) {
                _running = null;
                _frame = 0;
                return;
            }

            _frameStart += _running.Frames[_frame].Duration;
            _frame++;
        }
    }

    private AtlasData GetFrameTexture() {
        if (_running == null) {
            return _defaultTexture;
        }

        var texture = _running.Frames[_frame].Texture.GetTexture(true);
        return texture.HasArea ? texture : _defaultTexture;
    }
}
