using Alloy.UiLib.Core;
using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public sealed class AudioDeviceOption : Option {

    private const int ListWidth = 334;
    private const string DefaultName = "System Default";

    private readonly ValueSetting<string> _setting;
    private readonly DropDownList _list;
    private string[] _devices;

    public AudioDeviceOption(ValueSetting<string> setting, string label, string description) : base(setting, label, description, () => Audio.SetDevice(setting), controlWidth: ListWidth) {
        _setting = setting;
        _list = Control.AddChild(new DropDownList([DefaultName], ListWidth, OptionBox.BoxHeight));
        _list.AddEventListener(Event.Changed, () => {
            _setting.Set(_list.Index == 0 ? "" : _list.Value);
            OnChanged();
        });

        AddEventListener(Event.AddedToStage, () => AddEventListener(Event.EnterFrame, UpdateDevices));
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, UpdateDevices));
    }

    protected override void ShowValue() {
        _devices = Audio.Devices;
        _list.SetOptions([DefaultName, .._devices], Array.IndexOf(_devices, _setting.Value) + 1);
    }

    // They can be plugged in and out while the menu is open
    private void UpdateDevices() {
        if (_devices != Audio.Devices) {
            ShowValue();
        }
    }
}
