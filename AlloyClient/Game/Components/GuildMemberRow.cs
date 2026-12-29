using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components;

public sealed class GuildMemberRow : Sprite {

    public const int RowWidth = 1008;
    public const int RowHeight = 43;

    private const int PlaceX = 80;
    private const int NameX = 133;
    private const int FameX = 640;
    private const int IconSize = 28;
    private const int RankX = 700;
    private const int PromoteX = 893;
    private const int DemoteX = 933;
    private const int RemoveX = 973;
    private const int FontSize = 27;
    private const int InitiateIcon = 20; // the ones for higher ranks are before it

    private const uint TextColor = 0xB3B3B3;
    private const uint OwnColor = 0xFCC219;

    public Action<GuildMember, GuildRank> OnRankChange;
    public Action<GuildMember> OnRemove;

    private readonly ColorRect _background;

    /// <param name="ownRank"> The rank of who is looking at it </param>
    public GuildMemberRow(GuildMember member, int place, bool isOwn, int ownRank) {
        _background = AddChild(new ColorRect(new ColorRectConfig { Width = RowWidth, Height = RowHeight, Color = Color.Black, Alpha = 0 }));

        var color = isOwn ? OwnColor : TextColor;
        AlignRight(AddText($"{place}.", PlaceX, color));
        AddText(member.Name, NameX, color);
        AlignRight(AddText($"{member.Fame}", FameX, color));
        AddIcon("lofiObj3", 0xE2, FameX + 2);
        AddIcon("lofiInterfaceBig", InitiateIcon - (int)member.Rank / 10, RankX);
        AddText($"{member.Rank}", RankX + IconSize + 8, color);

        // Same rules as the server
        if (ownRank >= (int)GuildRank.Officer && (int)member.Rank < ownRank) {
            var promoted = member.Rank + 10;
            if ((int)promoted < ownRank) {
                AddArrow(true, PromoteX, () => OnRankChange(member, promoted));
            }

            if (member.Rank > GuildRank.Initiate) {
                AddArrow(false, DemoteX, () => OnRankChange(member, member.Rank - 10));
            }

            AddChild(new TextButton(new TextButtonConfig {
                Text = "X", X = RemoveX, Y = GetTextY(), FontSize = FontSize, ActiveColor = 0xFF5050, GlowStyle = new GlowStyle(Color.Black, 3), OnClicked = () => OnRemove(member)
            }));
        }

        AddEventListener(MouseEvent.MouseOver, () => _background.Alpha = 0.4f);
        AddEventListener(MouseEvent.MouseOut, () => _background.Alpha = 0);
    }

    private static int GetTextY() => (RowHeight - FontSize) / 2 - 3; // no anchors, they would move the texts up or down

    private SimpleText AddText(string text, int x, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = GetTextY(), FontSize = FontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));

    private void AddIcon(string sheet, int index, int x) => AddChild(new ObjectRect(new ObjectRectConfig {
        Texture = TextureHelper.FromGameAtlas(sheet, index), X = x, Y = (RowHeight - IconSize) / 2, Width = IconSize, Height = IconSize
    }));

    private void AddArrow(bool isUp, int x, Action onClick) {
        var arrow = AddChild(new ArrowButton(isUp));
        arrow.X = x;
        arrow.Y = (RowHeight - ArrowButton.ButtonHeight) / 2;
        arrow.AddEventListener(MouseEvent.LeftClick, onClick);
    }

    private static void AlignRight(SimpleText text) => text.X -= (int)text.TextWidth;
}
