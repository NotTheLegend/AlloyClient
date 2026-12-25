using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Game.Components.Options.OptionTypes;

public sealed class SliderOption : Option {

    private const int SliderHeight = 21;

    private readonly ValueSetting<float> _setting;
    private readonly Func<float, string> _getName;
    private readonly Slider _slider;
    private readonly SimpleText _text;

    public SliderOption(ValueSetting<float> setting, float min, float max, Func<float, string> getName, string label, string description, Action onChange = null, Func<bool> isEnabled = null) : base(setting, label, description, onChange, isEnabled) {
        _setting = setting;
        _getName = getName;
        _text = Control.AddChild(new SimpleText(new TextConfig { FontSize = 18, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = OptionBox.BoxWidth, Layout = new TextLayout(TextAlign.Center, false) }));
        _slider = Control.AddChild(new Slider(OptionBox.BoxWidth, SliderHeight, min, max));
        _slider.Y = OptionBox.BoxHeight - SliderHeight;
        _slider.AddEventListener(Event.Changed, () => {
            _setting.Set(_slider.Value);
            OnChanged();
        });
    }

    protected override void ShowValue() {
        _slider.SetValue(_setting.Value);
        _text.SetText(_getName(_setting.Value));
    }
}
