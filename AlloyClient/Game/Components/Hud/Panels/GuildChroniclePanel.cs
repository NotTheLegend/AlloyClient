using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class GuildChroniclePanel : Panel {

    public GuildChroniclePanel() {
        AddChild(CreateText("Guild Chronicle", 10, Color.White));
        AddChild(CreateButton("View", 82));
    }

    protected override void OnInteractKey() => UserInput.OpenOverlay.Dispatch(new GuildChronicleView());
}
