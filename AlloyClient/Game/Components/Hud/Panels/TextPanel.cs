using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class TextPanel : Panel {

    public TextPanel(string text) => AddChild(CreateText(text, 34, Color.White));
}
