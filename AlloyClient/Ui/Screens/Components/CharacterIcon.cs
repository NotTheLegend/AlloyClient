using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries;
using AlloyClient.Data;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class CharacterIcon : ObjectRect {

    public CharacterIcon(SavedCharacter character, int x, int y, int size) : base(new ObjectRectConfig { X = x, Y = y, Width = size, Height = size }) {
        var textures = ObjectLibrary.TypeToTextureData[ObjectLibrary.TypeToTextureData.ContainsKey(character.SkinType) ? character.SkinType : character.ObjectType];
        var mask = textures.HasMaskData ? textures.MaskTextures.FaceRight[0] : new AtlasData();
        SetTexture(TextureHelper.Create(textures.AnimatedTextures.FaceRight[0], TextureType.GameAtlas), mask);
        SetDyes(ItemLibrary.LookupDye(character.Dye1), ItemLibrary.LookupDye(character.Dye2), ItemLibrary.LookupDye(character.Dye3));
    }
}