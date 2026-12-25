using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public abstract class Option : Sprite {

    private const int LabelGap = 32;
    private const int FontSize = 24;
    private const int TooltipWidth = 240;
    private const int ResetSize = 20;
    private const int ResetGap = 5;

    public readonly string Label;

    protected readonly Container Control = new();

    private readonly ISettingType _setting;
    private readonly Action _onChange;
    private readonly Func<bool> _isEnabled;
    private readonly IconButton _resetButton;

    private Tooltip _tooltip;

    protected Option(ISettingType setting, string label, string description, Action onChange, Func<bool> isEnabled = null, int controlWidth = OptionBox.BoxWidth) {
        Label = label;
        _setting = setting;
        _onChange = onChange;
        _isEnabled = isEnabled;

        var text = AddChild(new SimpleText(new TextConfig { Text = label, X = controlWidth + LabelGap, Y = (OptionBox.BoxHeight - FontSize) / 2, FontSize = FontSize, Color = Color.RGB(0xB3B3B3), GlowStyle = new GlowStyle(Color.Black, 3) }));
        text.AddEventListener(MouseEvent.MouseOver, () => ShowTooltip(new TextTooltip(description, TooltipWidth)));
        text.AddEventListener(MouseEvent.MouseOut, HideTooltip);
        AddEventListener(Event.RemovedFromStage, HideTooltip);
        AddChild(Control);

        _resetButton = AddChild(new IconButton(new IconButtonConfig {
            Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 44, false), X = -ResetSize - ResetGap, Y = (OptionBox.BoxHeight - ResetSize) / 2, Width = ResetSize, Height = ResetSize, OnClick = () => {
                _setting.ResetToDefault();
                OnChanged();
            }
        }));
        _resetButton.AddEventListener(MouseEvent.MouseOver, () => ShowTooltip(new TextTooltip("Reset this option to default", TooltipWidth)));
        _resetButton.AddEventListener(MouseEvent.MouseOut, HideTooltip);
    }

    public void Refresh() {
        var isEnabled = _isEnabled == null || _isEnabled();
        Alpha = isEnabled ? 1f : 0.4f;
        Control.MouseChildren = isEnabled;
        _resetButton.MouseEnabled = isEnabled;
        ShowValue();
    }

    public void Reset() {
        _setting.ResetToDefault();
        _onChange?.Invoke();
    }

    protected abstract void ShowValue();

    protected void OnChanged() {
        _onChange?.Invoke();
        DispatchEvent(new Event(Event.Changed));
    }

    protected void ShowTooltip(Tooltip tooltip) => TooltipManager.AddTooltip(_tooltip = tooltip);

    protected void HideTooltip() => TooltipManager.RemoveTooltip(_tooltip);
}
