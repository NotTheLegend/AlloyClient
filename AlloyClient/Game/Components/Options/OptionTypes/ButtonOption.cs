using System.Linq;
using Alloy.UiLib.Core;
using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public sealed class ButtonOption : Option {

    public const int ListWidth = 334;

    private readonly ButtonSetting _setting;
    private readonly KeyOption[] _keys;
    private readonly string[] _names;
    private readonly DropDownList _list;

    public ButtonOption(ButtonSetting setting, KeyOption[] keys, string label, string description) : base(setting, label, description, null, controlWidth: ListWidth) {
        _setting = setting;
        _keys = keys;
        _names = ["None", ..keys.Select(key => key.Label)];
        _list = Control.AddChild(new DropDownList(_names, ListWidth, OptionBox.BoxHeight));
        _list.AddEventListener(Event.Changed, () => {
            _setting.Set(_list.Index == 0 ? null : _keys[_list.Index - 1].Setting);
            OnChanged();
        });
    }

    protected override void ShowValue() => _list.SetOptions(_names, Array.FindIndex(_keys, key => key.Setting == _setting.Input) + 1);
}
