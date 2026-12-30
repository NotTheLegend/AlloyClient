using System.Collections.Generic;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Menus;

public sealed class PlayerGroupMenu : Menu {

    private const int MinWidth = MenuOption.OptionWidth;

    private readonly List<Player> _players;

    private readonly MenuOption _teleport;

    public PlayerGroupMenu(List<Player> players) {
        _players = [..players];

        var y = 0;
        var width = MinWidth;
        if (Map.AllowPlayerTeleport) {
            _teleport = Content.AddChild(new MenuOption("lofiInterface2", 3, "Teleport", OnTeleportClick));

            Content.AddChild(new ColorRect(new ColorRectConfig { Y = 34, Width = MinWidth, Height = 1, Color = Color.RGB(0x1C1C1C), MouseEnabled = false }));
            y = 42;
        }

        foreach (var player in _players) {
            var row = Content.AddChild(new PlayerListItem(player));
            row.Y = y;
            y += PlayerListItem.RowHeight;
            width = Math.Max(width, row.Width);
        }

        Layout(width, y);
    }

    protected override void OnAddedToStage() {
        base.OnAddedToStage();
        AddEventListener(Event.EnterFrame, UpdateTeleport);
    }

    protected override void OnRemovedFromStage() {
        base.OnRemovedFromStage();
        RemoveEventListener(Event.EnterFrame, UpdateTeleport);
    }

    // grey while on cooldown
    private void UpdateTeleport() {
        if (_teleport != null) {
            _teleport.IsDark = Map.LocalPlayer is { MsUntilTeleport: > 0 };
        }
    }

    private void OnTeleportClick() {
        var self = Map.LocalPlayer;
        if (self == null) {
            return;
        }

        var target = _players.Find(self.CanTeleportTo);
        if (target != null) {
            self.TeleportTo(target);
        } else {
            Player.AddErrorLine("No players are eligible for teleporting");
        }

        MenuManager.Close();
    }
}
