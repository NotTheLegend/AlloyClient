using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Frames;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class GuildRegisterPanel : Panel {

    private const int CreationPrice = 1000; // same as the server
    private const int BuyButtonY = 64;

    private static bool IsInGuild => !string.IsNullOrEmpty(Map.LocalPlayer.Guild);

    private readonly SimpleText _text;
    private readonly CutEdgeButton _renounceButton;
    private readonly BuyButton _createButton;

    public GuildRegisterPanel() {
        _text = AddChild(CreateText("", 4, Color.White));
        _renounceButton = AddChild(CreateButton("Renounce", 100));
        _createButton = AddChild(new BuyButton("Create", 19, CreationPrice, Currency.Fame, 7));
        _createButton.X = (InteractPanel.PanelWidth - _createButton.Width) / 2;
        _createButton.Y = BuyButtonY;
        _createButton.AddEventListener(MouseEvent.LeftClick, OnInteractKey);
        Update();
    }

    public override void Update() {
        var player = Map.LocalPlayer;
        var text = IsInGuild ? $"{(GuildRank)player.GuildRank} of\n{player.Guild}" : "Create a Guild";
        if (text != _text.Text) {
            _text.SetText(text);
        }

        _renounceButton.Visible = IsInGuild;
        _createButton.Visible = !IsInGuild;
        _createButton.SetState(player.Fame >= CreationPrice);
    }

    protected override void OnInteractKey() {
        if (IsInGuild) {
            DialogManager.Enqueue(new Dialog("Renounce Guild", $"Are you sure you want to quit:\n{Map.LocalPlayer.Guild}", new DialogOption("Yes, I'll quit", Renounce), new DialogOption("No, I'll stay")));
        } else if (Map.LocalPlayer.Fame >= CreationPrice) {
            UserInput.OpenOverlay.Dispatch(new CreateGuildFrame());
        }
    }

    private static void Renounce() {
        if (Map.LocalPlayer == null) { // left the game with the dialog open
            return;
        }

        var packet = GuildRemove.CreatePacket();
        packet.Name = Map.LocalPlayer.Name;
        Client.QueuePacket(packet);
    }
}
