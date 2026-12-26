using System;
using Alloy.UiLib.Core;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;
using SDL;
using static SDL.SDL3;

namespace Alloy.UiLib.Input;

/// <summary>
/// OpenTK can't read controllers on linux and only partly on windows, so SDL does it. The one that was used last counts
/// </summary>
internal sealed unsafe class ControllerReader {

    private const float DeadZone = 0.24f;
    private const float PressAmount = 0.4f; // of a trigger or stick
    private const float ReleaseAmount = 0.3f;

    private readonly Stage _stage;
    private readonly bool _isAvailable;
    private SDL_Gamepad* _gamepad;

    public ControllerReader(Stage stage) {
        _stage = stage;

        var logger = UiRender.LogFactory.CreateLogger(nameof(ControllerReader));
        try {
            SDL_SetHint(SDL_HINT_NO_SIGNAL_HANDLERS, "1"u8); // or it takes over ctrl+c on linux
            SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1"u8); // there's no SDL window that could have the focus
            _isAvailable = SDL_Init(SDL_InitFlags.SDL_INIT_GAMEPAD);
            if (!_isAvailable) {
                logger.LogWarning($"Controllers don't work: {SDL_GetError()}");
            }
        } catch (DllNotFoundException e) {
            logger.LogWarning($"Controllers don't work: {e.Message}");
        }
    }

    public void Update() {
        if (!_isAvailable) {
            return;
        }

        SDL_Event args;
        while (SDL_PollEvent(&args)) {
            switch (args.Type) {
                case SDL_EventType.SDL_EVENT_GAMEPAD_ADDED:
                    var added = SDL_OpenGamepad(args.gdevice.which);
                    if (_gamepad == null) {
                        SetGamepad(added);
                    }
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_REMOVED:
                    var removed = SDL_GetGamepadFromID(args.gdevice.which);
                    if (_gamepad == removed) {
                        SetGamepad(null);
                    }
                    SDL_CloseGamepad(removed);
                    break;
                case SDL_EventType.SDL_EVENT_GAMEPAD_BUTTON_DOWN:
                    SetGamepad(SDL_GetGamepadFromID(args.gbutton.which));
                    break;
            }
        }

        if (_gamepad != null && UiRender.IsFocused) {
            Read();
        }
    }

    private void SetGamepad(SDL_Gamepad* gamepad) {
        if (_gamepad == gamepad) {
            return;
        }

        _gamepad = gamepad;
        if (gamepad == null) {
            _stage.SetController(ControllerType.None, 0);
            return;
        }

        var buttons = ControllerState.GetFlag(ControllerButton.LeftTrigger) | ControllerState.GetFlag(ControllerButton.RightTrigger);
        for (var button = ControllerButton.South; button <= ControllerButton.Touchpad; button++) {
            if (SDL_GamepadHasButton(gamepad, (SDL_GamepadButton)button)) {
                buttons |= ControllerState.GetFlag(button);
            }
        }

        _stage.SetController(GetControllerType(gamepad), buttons);
    }

    private static ControllerType GetControllerType(SDL_Gamepad* gamepad) => SDL_GetGamepadType(gamepad) switch {
        SDL_GamepadType.SDL_GAMEPAD_TYPE_PS3 or
        SDL_GamepadType.SDL_GAMEPAD_TYPE_PS4 or
        SDL_GamepadType.SDL_GAMEPAD_TYPE_PS5 => ControllerType.PlayStation,
        SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO or
        SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_LEFT or
        SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_RIGHT or
        SDL_GamepadType.SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR => ControllerType.Switch,
        _ => ControllerType.Xbox
    };

    private void Read() {
        var leftStick = ReadStick(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY);
        var rightStick = ReadStick(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX, SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY);
        _stage.SetControllerSticks(leftStick, rightStick);

        for (var button = ControllerButton.South; button <= ControllerButton.Touchpad; button++) {
            _stage.SetControllerButton(button, SDL_GetGamepadButton(_gamepad, (SDL_GamepadButton)button));
        }

        SetButton(ControllerButton.LeftTrigger, ReadAxis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFT_TRIGGER));
        SetButton(ControllerButton.RightTrigger, ReadAxis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER));

        SetDirection(ControllerButton.LeftStickUp, leftStick);
        SetDirection(ControllerButton.RightStickUp, rightStick);
    }

    // Only the direction it's pushed in the most
    private void SetDirection(ControllerButton up, Vector2 stick) {
        var isSideways = Math.Abs(stick.X) > Math.Abs(stick.Y);
        var x = isSideways ? stick.X : 0;
        var y = isSideways ? 0 : stick.Y;
        SetButton(up, -y);
        SetButton(up + 1, y);
        SetButton(up + 2, -x);
        SetButton(up + 3, x);
    }

    private void SetButton(ControllerButton button, float amount) => _stage.SetControllerButton(button, amount > (_stage.Controller.IsButtonDown(button) ? ReleaseAmount : PressAmount));

    private float ReadAxis(SDL_GamepadAxis axis) => SDL_GetGamepadAxis(_gamepad, axis) / (float)short.MaxValue;

    private Vector2 ReadStick(SDL_GamepadAxis xAxis, SDL_GamepadAxis yAxis) {
        var stick = new Vector2(ReadAxis(xAxis), ReadAxis(yAxis));
        var length = stick.Length;
        return length < DeadZone ? Vector2.Zero : stick / length * Math.Min(1f, (length - DeadZone) / (1f - DeadZone));
    }
}
