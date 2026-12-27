using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Elements;

/// <summary> The name of a guild, with the icon for the player's rank in it </summary>
public sealed class GuildText : Sprite {

    private const int IconSize = 32;
    private const int Gap = 2;
    private const int InitiateIcon = 20; // the ones for higher ranks are before it

    public GuildText(string name, int rank) {
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", InitiateIcon - rank / 10), Width = IconSize, Height = IconSize }));
        AddChild(new SimpleText(new TextConfig { Text = name, X = IconSize + Gap, Y = IconSize / 2, FontSize = 22, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.MiddleLeft }));
    }
}
