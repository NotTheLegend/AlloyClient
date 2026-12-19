using AlloyClient.Game.Objects;
using AlloyClient.Utils;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class PlayerListItem : Container {

    public const int RowHeight = 32;

    private const uint NameColor = 0xFCDF00;
    private const uint GuildColor = 0xA6FF5D;
    private const uint InfoColor = 0xB3B3B3;

    public readonly Player Player;

    public PlayerListItem(Player player) {
        Player = player;

        var textureData = player.TextureData;
        var portrait = textureData.HasAnimationData ? textureData.AnimatedTextures.FaceRight[0] : textureData.Texture;
        AddChild(new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.Create(portrait, TextureType.GameAtlas),
            Width = RowHeight,
            Height = RowHeight
        }));

        var name = AddChild(new SimpleText(new TextConfig {
            Text = player.Name,
            FontSize = 13,
            FontType = FontType.Bold,
            Color = Color.RGB(player.IsFellowGuild ? GuildColor : NameColor),
            GlowStyle = new GlowStyle(Color.Black, 0.5f),
            X = RowHeight + 2,
            Y = 8
        }));

        var className = string.IsNullOrEmpty(player.Properties.DisplayId) ? player.Properties.ObjectId : player.Properties.DisplayId;
        AddChild(new SimpleText(new TextConfig {
            Text = player.Level < 1 ? $"({className})" : $"({className} {player.Level})",
            FontSize = 13,
            Color = Color.RGB(InfoColor),
            GlowStyle = new GlowStyle(Color.Black, 0.5f),
            X = name.X + name.Width + 4,
            Y = 8
        }));
    }
}
