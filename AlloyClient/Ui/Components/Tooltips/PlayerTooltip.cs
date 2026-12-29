using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> The stats and equipment of another player </summary>
public sealed class PlayerTooltip : Tooltip {

    private const int Padding = 6;
    private const int BarHeight = 20;

    private readonly Player _player;
    private readonly StatusBar _hpBar;
    private readonly StatusBar _mpBar;
    private readonly EquippedGrid _equipment;

    private int _nextY = Padding;

    public PlayerTooltip(Player player) : base(0, 0) {
        _player = player;

        var background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4, Shadow));
        var item = AddChild(new PlayerListItem(player));
        item.X = Padding;
        item.Y = _nextY;
        _nextY += PlayerListItem.RowHeight + 2;

        AddNext(new RankText(player.Stars), RankText.TextHeight);
        var width = Math.Max(EquippedGrid.GridWidth, item.Width);
        if (!string.IsNullOrEmpty(player.Guild)) {
            width = Math.Max(width, AddNext(new GuildText(player.Guild, player.GuildRank), 32).Width);
        }

        _hpBar = AddNext(new StatusBar(EquippedGrid.GridWidth, BarHeight, 0xE03434, 0x545454, 0xFFFFFF, "HP"), BarHeight);
        _mpBar = AddNext(new StatusBar(EquippedGrid.GridWidth, BarHeight, 0x6084E0, 0x545454, 0xFFFFFF, "MP"), BarHeight);
        _equipment = AddNext(new EquippedGrid(player), 56);

        AddNext(new SimpleText(new TextConfig {
            Text = "(Click to open menu)", FontSize = 12, Color = Color.RGB(0xB3B3B3), GlowStyle = new GlowStyle(Color.Black, 0.5f), MaxWidth = width, Layout = new TextLayout(TextAlign.Center)
        }), 16);

        background.Resize(width + Padding * 2, _nextY + 2);
        Update();
    }

    private T AddNext<T>(T child, int height) where T : DisplayObject {
        child.X = Padding;
        child.Y = _nextY;
        _nextY += height + 4;
        return AddChild(child);
    }

    public void Update() {
        _hpBar.Update(_player.Hp, _player.MaxHp, _player.MaxHpBoost);
        _mpBar.Update(_player.Mp, _player.MaxMp, _player.MaxMpBoost);
        _equipment.Update();
    }
}
