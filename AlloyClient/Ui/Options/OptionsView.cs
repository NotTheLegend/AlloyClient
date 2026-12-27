using Alloy.UiLib.Core;
using AlloyClient.Game.Components;
using AlloyClient.Networking;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Components.Panels;

namespace AlloyClient.Ui.Options;

public sealed class OptionsView : Overlay {

    private readonly MenuBar _menuBar = new();
    private readonly OptionsPanel _panel = new("continue");

    public OptionsView() {
        AddChild(_menuBar);
        AddChild(_panel);
        _panel.AddHomeButton(GoHome);
        _panel.AddEventListener(OptionsPanel.CloseEvent, CloseOverlay);
    }

    private void GoHome() {
        _panel.Close();
        Client.Disconnect();
    }

    protected override void OnCancel() => _panel.Close();

    public override void CloseOverlay() {
        MouseChildren = false;
        base.CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    protected override void OnResize(ResizeEvent args) => _menuBar.OnResize(args);
}
