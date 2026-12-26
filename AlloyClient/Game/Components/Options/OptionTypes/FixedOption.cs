using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Game.Components.Options.OptionTypes;

// Only shows what a button does, it can't be changed
public sealed class FixedOption : Option {

    public FixedOption(string value, string label, string description) : base(new ButtonSetting(), label, description, null, () => false, ButtonOption.ListWidth) {
        Control.AddChild(new DropDownList([value], ButtonOption.ListWidth, OptionBox.BoxHeight));
    }

    protected override void ShowValue() { }
}
