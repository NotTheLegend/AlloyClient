using System.Collections.Generic;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class PlayerGroupTooltip : Tooltip {

    private const int Padding = 6;

    public readonly List<Player> Players = [];

    private readonly CutEdgePanel _background;
    private readonly Container _rows = new();
    private readonly SimpleText _clickText;

    public PlayerGroupTooltip(List<Player> players) : base(0, 0) {
        _background = AddChild(new CutEdgePanel(0x363636, 0x9B9B9B, 1, 4, Shadow));

        _rows.X = _rows.Y = Padding;
        AddChild(_rows);

        _clickText = AddChild(new SimpleText(new TextConfig {
            Text = "(Click to open menu)",
            FontSize = 12,
            Color = Color.RGB(0xB3B3B3),
            GlowStyle = new GlowStyle(Color.Black, 0.5f)
        }));

        SetPlayers(players);
    }

    public bool HasSamePlayers(List<Player> players) {
        if (players.Count != Players.Count) {
            return false;
        }

        for (var i = 0; i < players.Count; i++) {
            if (players[i] != Players[i]) {
                return false;
            }
        }

        return true;
    }

    public void SetPlayers(List<Player> players) {
        Players.Clear();
        Players.AddRange(players);
        _rows.RemoveChildren();

        var width = _clickText.Width;
        for (var i = 0; i < players.Count; i++) {
            var row = _rows.AddChild(new PlayerListItem(players[i]));
            row.Y = i * PlayerListItem.RowHeight;
            width = Math.Max(width, row.Width);
        }

        var height = players.Count * PlayerListItem.RowHeight;
        _clickText.X = Padding + (width - _clickText.Width) / 2;
        _clickText.Y = Padding + height + 2;
        _background.Resize(width + Padding * 2, height + _clickText.Height + Padding * 2 + 4);
    }
}
