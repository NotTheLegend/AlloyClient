using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Ui.Components.Elements;

public class TierText : Sprite {

    public TierText(ItemDesc item) {
        var (text, color) = TierTag.Get(item);
        AddChild(new SimpleText(new TextConfig {
            FontSize = 19,
            FontType = FontType.Bold,
            Text = text,
            Color = Color.RGB(color),
            GlowStyle = new GlowStyle(Color.Black, 3)
        }));
    }
}
