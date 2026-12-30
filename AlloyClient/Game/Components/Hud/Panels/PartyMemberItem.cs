using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Utils;
using AlloyClient.Assets;
using AlloyClient.Game.Objects;
using AlloyClient.Ui;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud.Panels;

/// <summary> One of the players in the <see cref="PartyPanel"/> </summary>
public sealed class PartyMemberItem : Sprite {

    public const int ItemWidth = InteractPanel.PanelWidth / 2;
    public const int ItemHeight = 32;

    private const int NameX = ItemHeight + 2;
    private const float LowHealth = 0.2f;

    public Player Player { get; private set; }

    private readonly ObjectRect _portrait;
    private readonly SimpleText _name;

    private Look _look;

    public PartyMemberItem() {
        AddChild(new ColorRect(new ColorRectConfig { Width = ItemWidth, Height = ItemHeight, Alpha = 0f })); // hit area
        _portrait = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas(0x0096), Width = ItemHeight, Height = ItemHeight }));
        _name = AddChild(new SimpleText(new TextConfig {
            Text = "", FontSize = 15, FontType = FontType.Bold, X = NameX, Y = 7, GlowStyle = new GlowStyle(Color.Black, 0.5f)
        }));
        _name.Scissor = new ScissorRect(-2, 0, ItemWidth - NameX, ItemHeight); // long names are cut
        MouseChildren = false;
        Visible = false;
    }

    public void Update(Player player) {
        Player = player;
        Visible = player != null;
        if (player == null) {
            return;
        }

        UpdatePortrait();
        _name.SetText(player.Name ?? "");
        _name.SetColor(Color.RGB(player.NameColor));

        var transform = player.Locked ? Transforms.Default : Transforms.Dark;
        if (player.Hp < player.MaxHp * LowHealth) { // flashes in red
            var strength = (float)Math.Abs(Math.Sin(Main.GetTime() / 200d)) * 0.5f;
            transform *= new ColorTransform(1f, 1f - strength, 1f - strength, 1f, (byte)(strength * 255), 0, 0, 0);
        }

        _portrait.ColorTransformation = transform;
        _name.ColorTransformation = transform;
    }

    private void UpdatePortrait() {
        var look = new Look(Player.TextureData, Player.DyeTextureR, Player.DyeTextureG, Player.DyeTextureB);
        if (look == _look) {
            return;
        }

        _look = look;
        var texture = look.Texture.HasAnimationData ? look.Texture.AnimatedTextures.FaceRight[0] : look.Texture.GetTexture();
        var mask = look.Texture.HasMaskData ? look.Texture.MaskTextures.FaceRight[0] : new AtlasData();
        _portrait.SetTexture(TextureHelper.Create(texture, TextureType.GameAtlas), mask);
        _portrait.SetDyes(look.DyeR, look.DyeG, look.DyeB);
    }

    private readonly record struct Look(TextureData Texture, AtlasData DyeR, AtlasData DyeG, AtlasData DyeB);
}
