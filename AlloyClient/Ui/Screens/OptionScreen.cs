using AlloyClient.Display;
using AlloyClient.Ui.Options;

namespace AlloyClient.Ui.Screens;

public class OptionScreen : ScreenBase {

    private readonly Screen _previous;
    private readonly OptionsPanel _panel = new("back");

    public OptionScreen(Screen previous) : base(ScreenBaseType.Options) {
        _previous = previous;
        AddChild(_panel);
        _panel.AddEventListener(OptionsPanel.CloseEvent, GoBack);
    }

    private void GoBack() {
        MouseChildren = false;
        ScreenManager.FadeTo(_previous);
    }
}
