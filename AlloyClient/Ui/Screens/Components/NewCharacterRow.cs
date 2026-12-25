using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Assets.Libraries;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class NewCharacterRow : CharacterRow {

    private static readonly ColorTransform Silhouette = new(0f, 0f, 0f, 0.5f);

    public NewCharacterRow() : base(0x545454, 0x777777, "New Character") {
        var type = ObjectLibrary.TypeToClassProps.Keys.ElementAt(Random.Shared.Next(FameUtils.ClassCount));
        var frame = ObjectLibrary.TypeToTextureData[type].AnimatedTextures.FaceRight[0];
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.Create(frame, TextureType.GameAtlas), X = 2, Y = 2, Width = 74, Height = 74 })).ColorTransformation = Silhouette;

        var openQuests = FameUtils.MaxStars - ClassUtils.GetStarCount();
        if (openQuests > 0) {
            AddQuest($"{openQuests} Class quests not yet completed");
        }
    }
}