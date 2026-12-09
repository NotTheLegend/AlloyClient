using OpenTK.Platform;

namespace Alloy.UiLib.Input;

public struct KeyboardState {
    
    private InternalState _internalState;
    
    public readonly bool IsKeyDown(Key key) => _internalState.IsDown(key);

    public readonly bool IsKeyUp(Key key) => _internalState.IsUp(key);

    public readonly bool IsShiftDown() => IsKeyDown(Key.LeftShift) || IsKeyDown(Key.RightShift);
    
    public readonly bool IsAltDown() => IsKeyDown(Key.LeftAlt) || IsKeyDown(Key.RightAlt);
    
    public readonly bool IsCtrlDown() => IsKeyDown(Key.LeftControl) || IsKeyDown(Key.RightControl);

    public readonly bool IsOnlyCtrlDown() => IsCtrlDown() && !IsShiftDown() && !IsAltDown();
    
    public readonly bool IsOnlyShiftDown() => !IsCtrlDown() && IsShiftDown() && !IsAltDown();
    
    public readonly bool IsOnlyAltDown() => !IsCtrlDown() && !IsShiftDown() && IsAltDown();

    internal bool SetKeyDown(Key key) {
        if (!_internalState.IsUp(key)) {
            return false;
        }
        
        _internalState.Set(key);
        return true;
    }

    internal bool SetKeyUp(Key key) {
        if (!_internalState.IsDown(key)) {
            return false;
        }
        
        _internalState.Clear(key);
        return true;
    }
    
    [System.Runtime.CompilerServices.InlineArray(8)]
    private struct InternalState {
        private uint _;

        private readonly bool Get(Key key) => (this[(int)key >> 5] & (1u << ((int)key & 31))) > 0;

        public void Set(Key key) => this[(int) key >> 5] |= 1u << ((int) key & 31);

        public void Clear(Key key) => this[(int) key >> 5] &= ~(1u << ((int) key & 31));
        
        public readonly bool IsDown(Key key) => Get(key);

        public readonly bool IsUp(Key key) => !Get(key);
    }
}

internal struct ManualTextInput {
    
    private const double InitDelay = 500; // ms
    private const double RepeatDelay = 33; //ms
    
    private Key _lastKeyDown;
    private double _nextTickTime;
    
    public bool OnManualTextInputDown(Key key, double time) {
        if (key != _lastKeyDown) {
            _lastKeyDown = key;
            _nextTickTime = time + InitDelay;
            return true;
        }

        if (time < _nextTickTime) {
            return false;
        }

        _nextTickTime = time + RepeatDelay;
        return true;
    }
    
    public void OnManualTextInputUp(Key key) {
        if (key != _lastKeyDown) {
            return;
        }

        _lastKeyDown = Key.Unknown;
    }
}