using System.Linq;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public sealed class ChoiceOption<T> : Option {

    private const double HoldTime = 1000;

    private readonly ValueSetting<T> _setting;
    private readonly T[] _choices;
    private readonly Func<T, string> _getName;
    private readonly Func<T, Sprite> _getIcon;
    private readonly int _iconSize;
    private readonly OptionBox _box;
    private readonly Timer _holdTimer = new(HoldTime, 1);
    private bool _showedChoices;

    public ChoiceOption(ValueSetting<T> setting, T[] choices, Func<T, string> getName, string label, string description, Action onChange = null, Func<bool> isEnabled = null, Func<T, Sprite> getIcon = null, int iconSize = 0) : base(setting, label, description, onChange, isEnabled) {
        _setting = setting;
        _choices = choices;
        _getName = getName;
        _getIcon = getIcon;
        _iconSize = iconSize;
        _box = Control.AddChild(new OptionBox(8));
        _box.AddEventListener(MouseEvent.LeftClick, () => Cycle(1));
        _box.AddEventListener(MouseEvent.RightClick, () => Cycle(-1));

        _holdTimer.AddEventListener(TimerEvent.Timer, ShowChoices);
        _box.AddEventListener(MouseEvent.LeftDown, StartHold);
        _box.AddEventListener(MouseEvent.RightDown, StartHold);
        _box.AddEventListener(MouseEvent.LeftUp, StopHold);
        _box.AddEventListener(MouseEvent.RightUp, StopHold);
        _box.AddEventListener(MouseEvent.MouseOut, StopHold);
        _box.AddEventListener(MouseEvent.ScrollVertical, OnScroll);
        AddEventListener(Event.RemovedFromStage, StopHold);
    }

    protected override void ShowValue() => _box.SetText(_getName(_setting.Value));

    private void Cycle(int step) {
        if (_showedChoices) {
            return;
        }

        var index = Array.IndexOf(_choices, _setting.Value);
        Select(index < 0 ? 0 : (index + step + _choices.Length) % _choices.Length); // the zoom can be anything
    }

    private void OnScroll(MouseEvent args) {
        if (!_box.IsActive) {
            return;
        }

        args.StopPropagation(); // the options would scroll too
        var index = Array.IndexOf(_choices, _setting.Value);
        var next = Math.Clamp(index - Math.Sign(args.VerticalDelta), 0, _choices.Length - 1);
        if (next != index) {
            Select(next);
            ShowChoices();
        }
    }

    private void Select(int index) {
        _setting.Set(_choices[index]);
        OnChanged();
    }

    private void StartHold() {
        StopHold();
        _showedChoices = false;
        _holdTimer.Start();
    }

    // The click comes after this, so _showedChoices stays until the next press
    private void StopHold() {
        _holdTimer.Reset();
        _box.SetActive(false);
        HideTooltip();
    }

    private void ShowChoices() {
        _showedChoices = true;
        _box.SetActive(true);
        var names = _choices.Select(_getName).ToArray();
        var selected = Array.IndexOf(_choices, _setting.Value);
        ShowTooltip(_getIcon == null ? new ChoiceTooltip(names, selected) : new ChoiceTooltip(names, _choices.Select(_getIcon).ToArray(), _iconSize, selected));
    }
}
