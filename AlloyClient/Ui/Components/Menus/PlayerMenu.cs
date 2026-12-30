using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Components.Menus;

/// <summary> What can be done with another player </summary>
public sealed class PlayerMenu : Menu {

    private const string BigIcons = "lofiInterfaceBig";
    private const string SmallIcons = "lofiInterface2";

    private readonly Player _player;
    private readonly MenuOption _teleport;

    private int _nextY;

    public PlayerMenu(Player player) {
        _player = player;

        var item = Content.AddChild(new PlayerListItem(player));
        var width = Math.Max(MenuOption.OptionWidth, item.Width);
        Content.AddChild(new ColorRect(new ColorRectConfig { Y = PlayerListItem.RowHeight + 4, Width = width, Height = 1, Color = Color.RGB(0x1C1C1C), MouseEnabled = false }));
        _nextY = PlayerListItem.RowHeight + 10;

        var self = Map.LocalPlayer;
        if (Map.AllowPlayerTeleport && self.CanTeleportTo(player)) {
            _teleport = AddOption(SmallIcons, 3, "Teleport", () => Map.LocalPlayer?.TeleportTo(player));
        }

        if (self.GuildRank >= (int)GuildRank.Officer && !string.IsNullOrEmpty(self.Guild) && string.IsNullOrEmpty(player.Guild)) {
            AddOption(BigIcons, 10, "Invite", InviteToGuild);
        }

        if (player.Locked) {
            AddOption(SmallIcons, 6, "Unlock", () => PartyData.UnlockPlayer(player));
        } else {
            AddOption(SmallIcons, 5, "Lock", () => PartyData.LockPlayer(player));
        }

        AddOption(BigIcons, 21, "Whisper", () => ChatBox.OnChatOpen.Dispatch($"/tell {player.Name} "));
        AddOption(BigIcons, 7, "Trade", RequestTrade);
        if (player.IsPartyMember) {
            AddOption(BigIcons, 13, "Remove Party", () => SendCommand("premove"));
        } else {
            AddOption(BigIcons, 13, "Party", () => SendCommand("pinvite"));
        }

        if (player.Ignored) {
            AddOption(BigIcons, 9, "Unignore", () => PartyData.UnignorePlayer(player));
        } else {
            AddOption(BigIcons, 8, "Ignore", () => PartyData.IgnorePlayer(player));
        }

        Layout(width, _nextY);
    }

    private MenuOption AddOption(string sheet, int icon, string text, Action onClick) {
        var option = Content.AddChild(new MenuOption(sheet, icon, text, () => {
            MenuManager.Close();
            onClick();
        }));
        option.Y = _nextY;
        _nextY += MenuOption.OptionHeight + 2;
        return option;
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

    private void InviteToGuild() {
        var packet = GuildInvite.CreatePacket();
        packet.Name = _player.Name;
        Client.QueuePacket(packet);
    }

    private void RequestTrade() {
        var packet = Networking.Packets.Outgoing.RequestTrade.CreatePacket();
        packet.Name = _player.Name;
        Client.QueuePacket(packet);
    }

    private void SendCommand(string command) {
        var packet = PlayerText.CreatePacket();
        packet.Text = $"/{command} {_player.Name}";
        Client.QueuePacket(packet);
    }
}
