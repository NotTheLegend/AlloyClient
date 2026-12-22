using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Extra;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Elements;

public sealed class StarsView : Container {

    private const int StarSize = 15;
    private const int Margin = 4;

    private static readonly ColorTransform Empty = new(0.5f, 0.5f, 0.5f, 1f);

    private readonly ObjectRect[] _stars = new ObjectRect[FameUtils.StarFameRequirements.Length];

    public StarsView() {
        var background = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBar, CutX = 7, CutY = 7, Width = _stars.Length * StarSize + Margin * 2, Height = StarSize + Margin * 2
        });
        background.SetColor(Color.RGB(0x252525));
        AddChild(background);

        for (var i = 0; i < _stars.Length; i++) {
            _stars[i] = AddChild(new ObjectRect(new ObjectRectConfig {
                Texture = TextureHelper.FromUiAtlas("CharacterList/StarGraphic", 0, false),
                X = Margin + i * StarSize,
                Y = Margin,
                Width = StarSize,
                Height = StarSize,
                OutlineEnabled = false,
                GlowEnabled = false,
            }));
        }
    }

    public void SetStars(int completed) {
        for (var i = 0; i < _stars.Length; i++) {
            _stars[i].ColorTransformation = i < completed ? Transforms.Default : Empty;
        }
    }
}