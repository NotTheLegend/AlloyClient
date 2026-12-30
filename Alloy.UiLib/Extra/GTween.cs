using System;
using System.Collections.Generic;
using Alloy.Common;
using Alloy.Engine;
using Alloy.UiLib.Core;

namespace Alloy.UiLib.Extra;

/// <summary>
/// Moves a property of a display object to a value over time and dispatches <see cref="TweenEvent"/> on it.
/// There's only one tween per object and property, a new one takes over from the current value
/// </summary>
public static class GTween {

    private static readonly List<Tween> Tweens = [];

    /// <param name="onDone"> Doesn't get called if another tween takes over, same for TweenDone </param>
    public static void To(DisplayObject target, TweenProperty property, float end, int durationMs, Easing ease = Easing.SineInOut, Action onDone = null) {
        Tweens.Find(t => t.IsRunning && t.Target == target && t.Property == property)?.Stop();

        var tween = new Tween(target, property, end, durationMs, ease, onDone);
        Tweens.Add(tween);
        target.DispatchEvent(new TweenEvent(TweenEvent.TweenStart, tween));
    }

    public static void FromTo(DisplayObject target, TweenProperty property, float start, float end, int durationMs, Easing ease = Easing.SineInOut, Action onDone = null) {
        Tween.SetValue(target, property, start);
        To(target, property, end, durationMs, ease, onDone);
    }

    internal static void Update(GameTime gameTime) {
        var count = Tweens.Count; // the ones started by listeners begin next frame
        if (count == 0) {
            return;
        }

        using var _ = AlloyTrace.Measure(UiLibEvents.Tweens);
        for (var i = 0; i < count; i++) {
            Tweens[i].Update(gameTime.ElapsedMs);
        }

        Tweens.RemoveAll(t => !t.IsRunning);
    }
}

public sealed class Tween {

    public readonly DisplayObject Target;
    public readonly TweenProperty Property;

    internal bool IsRunning { get; private set; } = true;

    private readonly float _start;
    private readonly float _end;
    private readonly int _durationMs;
    private readonly Easing _ease;
    private readonly Action _onDone;
    private double _elapsedMs;

    internal Tween(DisplayObject target, TweenProperty property, float end, int durationMs, Easing ease, Action onDone) {
        Target = target;
        Property = property;
        _start = GetValue(target, property);
        _end = end;
        _durationMs = durationMs;
        _ease = ease;
        _onDone = onDone;
    }

    internal void Stop() => IsRunning = false;

    internal void Update(double elapsedMs) {
        if (!IsRunning) {
            return;
        }

        _elapsedMs += elapsedMs;
        if (_elapsedMs < _durationMs) {
            SetValue(Target, Property, _start + (_end - _start) * (float)Ease(_elapsedMs / _durationMs));
            return;
        }

        SetValue(Target, Property, _end);
        IsRunning = false;
        Target.DispatchEvent(new TweenEvent(TweenEvent.TweenDone, this));
        _onDone?.Invoke();
    }

    private double Ease(double r) => _ease switch {
        Easing.SineInOut => -0.5 * (Math.Cos(r * Math.PI) - 1),
        Easing.BackInOut => (r *= 2) < 1 ? 0.5 * (r * r * (3.5949 * r - 2.5949)) : 0.5 * ((r -= 2) * r * (3.5949 * r + 2.5949) + 2),
        _ => r
    };

    private static float GetValue(DisplayObject target, TweenProperty property) => property switch {
        TweenProperty.X => target.X,
        TweenProperty.Y => target.Y,
        _ => target.Alpha
    };

    internal static void SetValue(DisplayObject target, TweenProperty property, float value) {
        switch (property) {
            case TweenProperty.X:
                target.X = (int)value;
                break;
            case TweenProperty.Y:
                target.Y = (int)value;
                break;
            case TweenProperty.Alpha:
                target.Alpha = value;
                break;
        }
    }
}

public enum TweenProperty {
    X,
    Y,
    Alpha
}

public enum Easing {
    Linear,
    SineInOut,
    BackInOut
}
