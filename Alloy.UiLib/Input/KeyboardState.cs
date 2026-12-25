using OpenTK.Platform;

namespace Alloy.UiLib.Input;

public struct KeyboardState {
    
    private InternalState _internalState;
    
    public readonly bool IsKeyDown(Scancode code) => _internalState.IsDown(code);

    public readonly bool IsKeyUp(Scancode code) => _internalState.IsUp(code);

    public readonly bool IsShiftDown() => IsKeyDown(Scancode.LeftShift) || IsKeyDown(Scancode.RightShift);
    
    public readonly bool IsAltDown() => IsKeyDown(Scancode.LeftAlt) || IsKeyDown(Scancode.RightAlt);
    
    public readonly bool IsCtrlDown() => IsKeyDown(Scancode.LeftControl) || IsKeyDown(Scancode.RightControl);

    public readonly bool IsOnlyCtrlDown() => IsCtrlDown() && !IsShiftDown() && !IsAltDown();
    
    public readonly bool IsOnlyShiftDown() => !IsCtrlDown() && IsShiftDown() && !IsAltDown();
    
    public readonly bool IsOnlyAltDown() => !IsCtrlDown() && !IsShiftDown() && IsAltDown();

    internal bool SetKeyDown(Scancode code) {
        if (!_internalState.IsUp(code)) {
            return false;
        }
        
        _internalState.Set(code);
        return true;
    }

    internal bool SetKeyUp(Scancode code) {
        if (!_internalState.IsDown(code)) {
            return false;
        }
        
        _internalState.Clear(code);
        return true;
    }
    
    [System.Runtime.CompilerServices.InlineArray(8)]
    private struct InternalState {
        private uint _;

        private readonly bool Get(Scancode code) => (this[(int)code >> 5] & (1u << ((int)code & 31))) > 0;

        public void Set(Scancode code) => this[(int) code >> 5] |= 1u << ((int) code & 31);

        public void Clear(Scancode code) => this[(int) code >> 5] &= ~(1u << ((int) code & 31));
        
        public readonly bool IsDown(Scancode code) => Get(code);

        public readonly bool IsUp(Scancode code) => !Get(code);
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