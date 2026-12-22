using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Elements;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public class DropDownOption<T> : Option {
    private readonly ValueSetting<T> _setting;
    private readonly DropDownList _list;

    private T[] _values;

    public DropDownOption(ValueSetting<T> setting, string[] labels, T[] values, int width, string desc, string tooltipDesc, Action changeCallback) : base(setting, desc, tooltipDesc) {
        _setting = setting;
        _values = values;

        _list = AddChild(new DropDownList(labels, width, KeyCodeBox.BoxHeight));
        DescText.X += width - KeyCodeBox.BoxWidth;

        Refresh();
        _list.AddEventListener(Event.Changed, () => {
            _setting.Set(_values[_list.Index]);
            changeCallback.Invoke();
        });
    }

    public void SetOptions(string[] labels, T[] values) {
        _values = values;
        _list.SetOptions(labels, GetIndex());
    }

    public override void Refresh() => _list.SetIndex(GetIndex());

    private int GetIndex() => Math.Max(0, Array.IndexOf(_values, _setting.Value));

    public override void SetDisabled(bool val) {
        _disabled = val;
        // TODO: SetDisabled for DropDownOption
    }
}
