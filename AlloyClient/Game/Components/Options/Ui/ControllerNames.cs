using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Options.Ui;

public static class ControllerNames {

    public static string Get(ControllerButton button, ControllerType type) => type switch {
        ControllerType.PlayStation => GetPlayStation(button),
        ControllerType.Switch => GetSwitch(button),
        _ => GetXbox(button)
    };

    private static string GetXbox(ControllerButton button) => button switch {
        ControllerButton.South => "A",
        ControllerButton.East => "B",
        ControllerButton.West => "X",
        ControllerButton.North => "Y",
        ControllerButton.Select => "View",
        ControllerButton.Start => "Menu",
        ControllerButton.LeftShoulder => "LB",
        ControllerButton.RightShoulder => "RB",
        ControllerButton.LeftTrigger => "LT",
        ControllerButton.RightTrigger => "RT",
        _ => GetCommon(button)
    };

    private static string GetPlayStation(ControllerButton button) => button switch {
        ControllerButton.South => "Cross",
        ControllerButton.East => "Circle",
        ControllerButton.West => "Square",
        ControllerButton.North => "Triangle",
        ControllerButton.Select => "Share/Create",
        ControllerButton.Start => "Options",
        ControllerButton.LeftShoulder => "L1",
        ControllerButton.RightShoulder => "R1",
        ControllerButton.LeftTrigger => "L2",
        ControllerButton.RightTrigger => "R2",
        ControllerButton.LeftStick => "L3",
        ControllerButton.RightStick => "R3",
        ControllerButton.Share => "Microphone",
        _ => GetCommon(button)
    };

    private static string GetSwitch(ControllerButton button) => button switch {
        ControllerButton.South => "B",
        ControllerButton.East => "A",
        ControllerButton.West => "Y",
        ControllerButton.North => "X",
        ControllerButton.Select => "Minus",
        ControllerButton.Start => "Plus",
        ControllerButton.LeftShoulder => "L",
        ControllerButton.RightShoulder => "R",
        ControllerButton.LeftTrigger => "ZL",
        ControllerButton.RightTrigger => "ZR",
        ControllerButton.Share => "Capture",
        _ => GetCommon(button)
    };

    private static string GetCommon(ControllerButton button) => button switch {
        ControllerButton.LeftStick => "Left Stick Press",
        ControllerButton.RightStick => "Right Stick Press",
        ControllerButton.DPadUp => "D-Pad Up",
        ControllerButton.DPadDown => "D-Pad Down",
        ControllerButton.DPadLeft => "D-Pad Left",
        ControllerButton.DPadRight => "D-Pad Right",
        ControllerButton.RightPaddle1 => "Right Paddle 1",
        ControllerButton.LeftPaddle1 => "Left Paddle 1",
        ControllerButton.RightPaddle2 => "Right Paddle 2",
        ControllerButton.LeftPaddle2 => "Left Paddle 2",
        _ => $"{button}"
    };
}
