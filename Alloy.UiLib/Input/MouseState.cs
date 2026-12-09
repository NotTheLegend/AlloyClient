using Alloy.UiLib.Utils;
using OpenTK.Mathematics;
using OpenTK.Platform;

namespace Alloy.UiLib.Input;

public struct MouseState {
    
    private InternalMouseState _state;
    private Vector2 _scrollDelta;
    private Vector2 _mousePosition;

    public readonly bool IsButtonDown(MouseButton button) => _state.IsSet(button.AsFlag());

    public readonly bool IsButtonUp(MouseButton button) => !_state.IsSet(button.AsFlag());

    public readonly Vector2 GetScrollDelta() => _scrollDelta;
    
    public readonly float GetVerticalScrollDelta() => _scrollDelta.Y;

    public readonly float GetHorizontalScrollDelta() => _scrollDelta.X;

    public readonly Vector2i GetMousePosition() => new((int) _mousePosition.X, (int)_mousePosition.Y);

    internal bool SetButtonDown(MouseButton button) => _state.TrySet(button.AsFlag());

    internal bool SetButtonUp(MouseButton button) => _state.TryClear(button.AsFlag());

    internal void SetScrollDelta(Vector2 delta) => _scrollDelta = delta;
    
    internal void SetPosition(Vector2 position) => _mousePosition = position;
    
    private struct InternalMouseState {
        private MouseButtonFlags _flags;

        public readonly bool IsSet(MouseButtonFlags buttonFlag) => (_flags & buttonFlag) != 0;

        public bool TrySet(MouseButtonFlags buttonFlag) {
            var wasSet = (_flags & buttonFlag) != 0;
            _flags |= buttonFlag;
            return !wasSet;
        }

        public bool TryClear(MouseButtonFlags buttonFlag) {
            var wasSet = (_flags & buttonFlag) != 0;
            _flags &= ~buttonFlag;
            return wasSet;
        }
    }
    
}