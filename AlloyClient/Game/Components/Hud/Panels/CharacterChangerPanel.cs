using Alloy.UiLib.Core;
using AlloyClient.Networking;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class CharacterChangerPanel : Panel {

    public CharacterChangerPanel() {
        AddChild(CreateText("Change Characters", 10, Color.White));
        AddChild(CreateButton("Change", 82));
    }

    protected override void OnInteractKey() => Client.Disconnect(); // the game goes to the character list
}
