using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud;

public sealed class CharacterDetails : Sprite {
    
    private readonly ObjectRect _skin;
    private readonly SimpleText _name;

    public CharacterDetails() {
        _skin = new ObjectRect(new ObjectRectConfig { Width = 30, Height = 30 });
        _skin.Y = 4;
        _skin.X = 4;
        AddChild(_skin);
        _name = new SimpleText(new TextConfig {
            Text = "test",
            FontSize = 25,
            FontType = FontType.Bold,
            X = 40,
            Y = 20,
            Color = Color.RGB(0xdadada),
            Anchor = UiAnchor.MiddleLeft
        });
        AddChild(_name);
    }

    public void Update() {
        var player = Map.LocalPlayer;
        var textures = player.TextureData;
        var skin = textures.HasAnimationData ? textures.AnimatedTextures.FaceRight[0] : textures.GetTexture();
        var mask = textures.HasMaskData ? textures.MaskTextures.FaceRight[0] : new AtlasData();

        _name.SetText(player.Name);
        _skin.SetTexture(TextureHelper.Create(skin, TextureType.GameAtlas), mask);
        _skin.SetDyes(player.DyeTextureR, player.DyeTextureG, player.DyeTextureB);
    }
}