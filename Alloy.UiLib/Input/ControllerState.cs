using Alloy.UiLib.Core;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Input;

public struct ControllerState {

    private readonly uint _existingButtons;
    private uint _buttons;
    private Vector2 _leftStick;
    private Vector2 _rightStick;

    public readonly ControllerType Type;

    internal ControllerState(ControllerType type, uint existingButtons) {
        Type = type;
        _existingButtons = existingButtons;
    }

    public readonly bool IsConnected => Type != ControllerType.None;

    public readonly bool HasButton(ControllerButton button) => (_existingButtons & GetFlag(button)) != 0;

    public readonly bool IsButtonDown(ControllerButton button) => (_buttons & GetFlag(button)) != 0;

    public readonly bool IsButtonUp(ControllerButton button) => !IsButtonDown(button);

    /// <summary>
    /// Zero when it's let go and a length of 1 when it's pushed all the way, Y goes down like on the screen
    /// </summary>
    public readonly Vector2 GetLeftStick() => _leftStick;

    public readonly Vector2 GetRightStick() => _rightStick;

    internal static uint GetFlag(ControllerButton button) => 1u << (int)button;

    internal bool SetButton(ControllerButton button, bool isDown) {
        if (IsButtonDown(button) == isDown) {
            return false;
        }

        _buttons ^= GetFlag(button);
        return true;
    }

    internal void SetSticks(Vector2 left, Vector2 right) {
        _leftStick = left;
        _rightStick = right;
    }

    internal void Release() {
        _buttons = 0;
        SetSticks(Vector2.Zero, Vector2.Zero);
    }
}
