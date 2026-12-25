using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class WardrobePanel : Panel {

    public WardrobePanel() {
        AddChild(CreateText("Change Skin", 10, Color.White));
        AddChild(CreateButton("Choose", 82));
    }

    protected override void OnInteractKey() => UserInput.OpenOverlay.Dispatch(new WardrobeView());
}
