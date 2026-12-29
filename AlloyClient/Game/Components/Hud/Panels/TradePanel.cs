using System.Linq;
using Alloy.UiLib.Core;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui.Components.Buttons;

namespace AlloyClient.Game.Components.Hud.Panels;

/// <summary> Takes the place of everything below the minimap during a trade </summary>
public sealed class TradePanel : Sprite {

    private const int InventoryX = (HudView.HudWidth - TradeInventory.InventoryWidth) / 2;
    private const int InventoryGap = 8;
    private const int ButtonWidth = 96;
    private const int ButtonHeight = 32;
    private const int ButtonY = (TradeInventory.InventoryHeight + InventoryGap) * 2;

    /// <summary> The one for the trade that we're in, null when there isn't any </summary>
    public static TradePanel Current { get; private set; }

    private readonly TradeInventory _myInventory;
    private readonly TradeInventory _yourInventory;
    private readonly TradeButton _tradeButton;

    public TradePanel(TradeItem[] myItems, string yourName, TradeItem[] yourItems) {
        _myInventory = AddChild(new TradeInventory(Map.LocalPlayer.Name, myItems, true));
        _myInventory.X = InventoryX;
        _myInventory.AddEventListener(Event.Changed, OnMyOfferChanged);

        _yourInventory = AddChild(new TradeInventory(yourName, yourItems, false));
        _yourInventory.X = InventoryX;
        _yourInventory.Y = TradeInventory.InventoryHeight + InventoryGap;

        var cancelButton = AddChild(new CutEdgeButton("Cancel", ButtonWidth, ButtonHeight, 19));
        cancelButton.X = HudView.HudWidth / 4 - ButtonWidth / 2;
        cancelButton.Y = ButtonY;
        cancelButton.AddEventListener(MouseEvent.LeftClick, Cancel);

        _tradeButton = AddChild(new TradeButton(ButtonWidth, ButtonHeight));
        _tradeButton.X = HudView.HudWidth * 3 / 4 - ButtonWidth / 2;
        _tradeButton.Y = ButtonY;
        _tradeButton.AddEventListener(MouseEvent.LeftClick, Accept);

        AddEventListener(Event.AddedToStage, () => {
            Current = this;
            Stage.AddEventListener(Event.Activate, CheckTrade); // it could have changed while the window wasn't being looked at
        });
        AddEventListener(Event.RemovedFromStage, () => {
            Stage.RemoveEventListener(Event.Activate, CheckTrade);
            if (Current == this) {
                Current = null;
            }
        });
        CheckTrade();
    }

    public void SetYourOffer(bool[] offer) {
        _yourInventory.SetOffer(offer);
        CheckTrade();
    }

    /// <summary> The other player accepted these offers, one of them could have changed since </summary>
    public void OnAccepted(bool[] myOffer, bool[] yourOffer) {
        if (_myInventory.Offer.SequenceEqual(myOffer) && _yourInventory.Offer.SequenceEqual(yourOffer)) {
            _yourInventory.SetMessage(TradeMessage.Accepted);
        }
    }

    private void OnMyOfferChanged() {
        var packet = ChangeTrade.CreatePacket();
        packet.Offers = _myInventory.Offer.ToArray(); // it's sent later
        Client.QueuePacket(packet);
        CheckTrade();
    }

    private static void Cancel() {
        Client.QueuePacket(CancelTrade.CreatePacket());
        HudView.ShowTrade.Dispatch(null);
    }

    private void Accept() {
        var packet = AcceptTrade.CreatePacket();
        packet.MyOffer = _myInventory.Offer.ToArray();
        packet.YourOffer = _yourInventory.Offer.ToArray();
        Client.QueuePacket(packet);
        _myInventory.SetMessage(TradeMessage.Accepted);
        _tradeButton.Disable("Waiting");
    }

    private void CheckTrade() {
        var canReceive = HasSpace(_myInventory, _yourInventory);
        var canGive = HasSpace(_yourInventory, _myInventory);
        _myInventory.SetMessage(canReceive ? TradeMessage.ClickItems : TradeMessage.NotEnoughSpace);
        _yourInventory.SetMessage(canGive ? TradeMessage.Waiting : TradeMessage.NotEnoughSpace);
        if (canReceive && canGive) {
            _tradeButton.Reset();
        } else {
            _tradeButton.Disable();
        }
    }

    private static bool HasSpace(TradeInventory inventory, TradeInventory other) => other.IncludedCount <= inventory.IncludedCount + inventory.EmptyCount;
}
