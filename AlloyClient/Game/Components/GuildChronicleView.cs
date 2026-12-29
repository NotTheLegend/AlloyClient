using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Panels;
using AlloyClient.Utils;
using OpenTK.Platform;

namespace AlloyClient.Game.Components;

/// <summary> The members of our guild, the officers can also change them here </summary>
public sealed class GuildChronicleView : Overlay {

    private const int MaxMembers = 50; // same as the server
    private const int ScrollbarSpace = 22;
    private const int ViewWidth = GuildMemberRow.RowWidth + ScrollbarSpace;
    private const int ViewHeight = 680;
    private const int ListY = 72;
    private const int ButtonWidth = 144;
    private const int ButtonHeight = 36;
    private const int ButtonY = ViewHeight - ButtonHeight;
    private const int FameIconSize = 32;
    private const uint TextColor = 0xB3B3B3;

    /// <summary> The one that's open, null when there isn't any </summary>
    public static GuildChronicleView Current { get; private set; }

    private readonly SimpleText _title;
    private readonly SimpleText _message;
    private readonly SimpleText _fame;
    private readonly ObjectRect _fameIcon;
    private readonly ScrollableContainerV _list;

    private GuildMember[] _members = [];
    private Action _pendingChange; // what to do with the list once the server accepts it

    public GuildChronicleView() {
        AddChild(new ColorRect(new ColorRectConfig { Width = ViewWidth, Height = ViewHeight, Alpha = 0 })); // a stable size, without anything inside
        _title = AddChild(CreateText("", 43, ViewWidth / 2, 28, UiAnchor.Middle));
        _message = AddChild(CreateText("Loading...", 29, ViewWidth / 2, ViewHeight / 2, UiAnchor.Middle));
        _fameIcon = AddChild(new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE2), X = ViewWidth - ScrollbarSpace - FameIconSize, Y = 28 - FameIconSize / 2, Width = FameIconSize, Height = FameIconSize
        }));
        _fame = AddChild(CreateText("", 29, _fameIcon.X - 4, 28, UiAnchor.MiddleRight));
        _fameIcon.Visible = false;
        _list = AddChild(new ScrollableContainerV(new ScrollableContainerConfig { Y = ListY, Width = ViewWidth, Height = ButtonY - ListY - 16 }));

        var button = AddChild(new CutEdgeButton("Continue", ButtonWidth, ButtonHeight));
        button.X = (ViewWidth - ButtonWidth) / 2;
        button.Y = ButtonY;
        button.AddEventListener(MouseEvent.LeftClick, CloseOverlay);

        AddEventListener(AppRequests.GetGuild(), OnGuildReceived);
    }

    private static SimpleText CreateText(string text, int fontSize, int x, int y, UiAnchor anchor) => new(new TextConfig {
        Text = text, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), X = x, Y = y, Anchor = anchor
    });

    /// <summary> What the server answered to the last change </summary>
    public void OnResult(bool success, string error) {
        var change = _pendingChange;
        _pendingChange = null;
        _list.Content.MouseChildren = true;

        if (!success) {
            DialogManager.Enqueue(new Dialog("Error", error, new DialogOption("Ok")));
            return;
        }

        // Asking for the list again could be faster than the server saving it
        change?.Invoke();
        ShowMembers();
    }

    public override void CloseOverlay() {
        if (Current != this) { // already closing
            return;
        }

        Current = null;
        MouseChildren = false;
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        base.CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    protected override void OnAddedToStage() {
        Current = this;
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
    }

    protected override void OnRemovedFromStage() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        if (Current == this) {
            Current = null;
        }
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
        X = (args.Width - (int)(ViewWidth * Scale.X)) / 2;
        Y = (args.Height - (int)(ViewHeight * Scale.Y)) / 2;
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape) {
            args.StopImmediatePropagation(); // it can also be the key for the options
            CloseOverlay();
        }
    }

    private void OnGuildReceived(GuildData guild) {
        GlobalData.Remove<AppRequestFailedFlag>(); // or the next request is aborted
        _message.SetText(guild.Error);
        if (guild.Error != "") {
            return;
        }

        _title.SetText(guild.Name);
        _fame.SetText($"{guild.Fame}");
        _fameIcon.Visible = true;
        _members = guild.Members;
        ShowMembers();
        _list.SetPosition(0);
    }

    private void ShowMembers() {
        var player = Map.LocalPlayer;
        if (player == null) { // left the game
            return;
        }

        _list.Content.RemoveChildren();
        _members = _members.OrderByDescending(m => m.Rank).ThenByDescending(m => m.Fame).ThenBy(m => m.Name).ToArray();
        for (var i = 0; i < _members.Length; i++) {
            var row = new GuildMemberRow(_members[i], i + 1, _members[i].Name == player.Name, player.GuildRank);
            row.Y = i * GuildMemberRow.RowHeight;
            row.OnRankChange = AskRankChange;
            row.OnRemove = AskRemove;
            _list.Content.AddChild(row);
        }

        var openSlots = MaxMembers - _members.Length;
        if (openSlots > 0) {
            _list.Content.AddChild(CreateText(openSlots == 1 ? "1 open slot" : $"{openSlots} open slots", 29, GuildMemberRow.RowWidth / 2, _members.Length * GuildMemberRow.RowHeight + 32, UiAnchor.Middle));
        }
    }

    private void AskRankChange(GuildMember member, GuildRank rank) {
        var action = rank > member.Rank ? "Promote" : "Demote";
        Ask($"{action} {member.Name}", $"Are you sure you want to {action.ToLowerInvariant()} {member.Name} to {rank}?", action, () => member.Rank = rank, () => {
            var packet = ChangeGuildRank.CreatePacket();
            packet.Name = member.Name;
            packet.GuildRank = (int)rank;
            Client.QueuePacket(packet);
        });
    }

    private void AskRemove(GuildMember member) =>
        Ask($"Remove {member.Name}", $"Are you sure you want to remove {member.Name} from the guild?", "Remove", () => _members = _members.Where(m => m != member).ToArray(), () => {
            var packet = GuildRemove.CreatePacket();
            packet.Name = member.Name;
            Client.QueuePacket(packet);
        });

    private void Ask(string title, string message, string confirm, Action change, Action send) => DialogManager.Enqueue(new Dialog(title, message, new DialogOption(confirm, () => {
        if (Current != this || _pendingChange != null) { // closed with the dialog open
            return;
        }

        _pendingChange = change;
        _list.Content.MouseChildren = false;
        send();
    }), new DialogOption("Cancel")));
}
