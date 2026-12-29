using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Frames;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class NameChangerPanel : Panel {

    private const int Price = 1000; // same as the server
    private const int BuyButtonY = 64;

    private readonly SimpleText _text;
    private readonly BuyButton _button;

    public NameChangerPanel() {
        _text = AddChild(CreateText("", 4, Color.White));
        _button = AddChild(new BuyButton("Change", 19, Price, Currency.Gold, 7));
        _button.X = (InteractPanel.PanelWidth - _button.Width) / 2;
        _button.Y = BuyButtonY;
        _button.AddEventListener(MouseEvent.LeftClick, OnInteractKey);
        Update();
    }

    public override void Update() {
        _text.SetText($"Your name is:\n{Map.LocalPlayer.Name}");
        _button.SetState(Map.LocalPlayer.Credits >= Price);
    }

    protected override void OnInteractKey() {
        if (Map.LocalPlayer.Credits >= Price) {
            UserInput.OpenOverlay.Dispatch(new ChangeNameFrame());
        }
    }
}
