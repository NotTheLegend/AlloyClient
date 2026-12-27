using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Extra;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Elements;

public sealed class StarIcon : ObjectRect {

    public StarIcon(int size, ColorTransform color) : base(new ObjectRectConfig {
        Texture = TextureHelper.FromUiAtlas("CharacterList/StarGraphic", 0, false), Width = size, Height = size, OutlineEnabled = false, GlowEnabled = false
    }) {
        ColorTransformation = color;
    }
}
