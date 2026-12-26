using Alloy.UiLib.Core;
using AlloyClient.Game.Components.Options.Ui;
using OpenTK.Platform;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public sealed class KeyOption : Option {

    private const int BlinkTime = 400;

    public static bool IsListening { get; private set; }

    public readonly InputSetting Setting;

    private readonly OptionBox _box;

    public KeyOption(InputSetting setting, string label, string description, Func<bool> isEnabled = null) : base(setting, label, description, () => Settings.UnbindOthers(setting), isEnabled) {
        Setting = setting;
        _box = Control.AddChild(new OptionBox(0));
        _box.AddEventListener(MouseEvent.LeftClick, StartListening);
        AddEventListener(Event.RemovedFromStage, StopListening);
    }

    protected override void ShowValue() => _box.SetText(KeyNames.Get(Setting.Key));

    private void StartListening() {
        if (IsListening) {
            return;
        }

        IsListening = true;
        _box.SetActive(true);
        AddEventListener(Event.EnterFrame, Blink);
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.AddEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        Stage.AddEventListener(MouseEvent.LeftDown, OnLeftDown, true);
        Stage.AddEventListener(ControllerEvent.ButtonDown, OnControllerDown);
    }

    private void StopListening() {
        if (!_box.IsActive) {
            return;
        }

        IsListening = false;
        _box.SetActive(false);
        RemoveEventListener(Event.EnterFrame, Blink);
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.RemoveEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        Stage.RemoveEventListener(MouseEvent.LeftDown, OnLeftDown, true);
        Stage.RemoveEventListener(ControllerEvent.ButtonDown, OnControllerDown);
        ShowValue();
    }

    private void Blink() => _box.SetText((int)(Stage.GameTime.TotalMs / BlinkTime) % 2 == 0 ? "" : "[Hit Key]");

    private void OnLeftDown(MouseEvent args) {
        if (args.Target != _box) {
            StopListening();
        }
    }

    private void OnControllerDown(ControllerEvent args) {
        args.StopPropagation();
        StopListening();
    }

    private static void OnKeyDown(KeyboardEvent args) => args.StopPropagation(); // or it moves the focus as well

    private void OnKeyUp(KeyboardEvent args) {
        StopListening();
        if (args.Code == Scancode.Escape) {
            Setting.Set(Scancode.Unknown);
            OnChanged();
        } else if (!Settings.Options.Equals(args.Code)) {
            Setting.Set(args.Code);
            OnChanged();
        }
    }
}
