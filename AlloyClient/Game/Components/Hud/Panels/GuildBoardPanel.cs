using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class GuildBoardPanel : Panel {

    public GuildBoardPanel() {
        AddChild(CreateText("Guild Board", 10, Color.White));
        AddChild(CreateButton("View", 82));
    }

    protected override void OnInteractKey() => UserInput.OpenOverlay.Dispatch(new GuildBoardView());
}
