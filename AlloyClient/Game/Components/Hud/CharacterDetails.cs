using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Options;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud;

public sealed class CharacterDetails : Sprite {

    private const int SkinX = 4;
    private const int NameX = 40;
    private const int BoostWidth = 14; // how much the skin and name move to make room for the icon
    private const int BoostSize = 24;
    private const int ButtonSize = 24;
    private const int ButtonGap = 4;
    private const int OptionsX = Minimap.MapSize - ButtonSize;
    private const int NexusX = OptionsX - ButtonGap - ButtonSize;
    private const int StatsX = NexusX - ButtonGap - ButtonSize;

    private readonly ObjectRect _skin;
    private readonly SimpleText _name;
    private readonly IconButton _nexusButton;
    private readonly BoostIcon _boostIcon;

    public CharacterDetails() {
        _skin = new ObjectRect(new ObjectRectConfig { Width = 30, Height = 30 });
        _skin.Y = 4;
        _skin.X = SkinX;
        AddChild(_skin);
        _name = new SimpleText(new TextConfig {
            Text = "test",
            FontSize = 25,
            FontType = FontType.Bold,
            X = NameX,
            Y = 20,
            Color = Color.RGB(0xdadada),
            Anchor = UiAnchor.MiddleLeft
        });
        AddChild(_name);

        _boostIcon = AddChild(new BoostIcon(BoostSize));
        _boostIcon.X = 3;
        _boostIcon.Y = 10;

        _nexusButton = AddButton(6, NexusX, "Nexus", Settings.Escape, UserInput.EscapeToNexus);
        AddButton(25, StatsX, "Character Stats", Settings.CharacterStats, () => UserInput.OpenOverlay.Dispatch(new CharacterStatsView()));
        AddButton(5, OptionsX, "Options", Settings.Options, () => UserInput.OpenOverlay.Dispatch(new OptionsView()));
    }

    private IconButton AddButton(int icon, int x, string tooltip, InputSetting hotkey, Action onClick) => AddChild(new IconButton(new IconButtonConfig {
        Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", icon, 1), X = x, Y = 8, Width = ButtonSize, Height = ButtonSize, InactiveColor = 0x6B6B6B, Tooltip = tooltip, Hotkey = hotkey, OnClick = onClick
    }));

    public void OnNewMap() => _nexusButton.SetState(Map.Name != Const.NexusName);

    public void Update() {
        var player = Map.LocalPlayer;
        var textures = player.TextureData;
        var skin = textures.HasAnimationData ? textures.AnimatedTextures.FaceRight[0] : textures.GetTexture();
        var mask = textures.HasMaskData ? textures.MaskTextures.FaceRight[0] : new AtlasData();

        _boostIcon.Update(player.LootDropBoostTime, player.LootTierBoostTime);
        var offset = _boostIcon.Visible ? BoostWidth : 0;
        _skin.X = SkinX + offset;
        _name.X = NameX + offset;

        _name.SetText(player.Name);
        _name.Scale = new Vector2(Math.Min(1, (StatsX - ButtonGap - _name.X) / _name.TextWidth));
        _skin.SetTexture(TextureHelper.Create(skin, TextureType.GameAtlas), mask);
        _skin.SetDyes(player.DyeTextureR, player.DyeTextureG, player.DyeTextureB);
    }
}