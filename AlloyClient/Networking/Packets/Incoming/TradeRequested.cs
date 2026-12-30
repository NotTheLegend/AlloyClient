using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Game.Objects;
using AlloyClient.Networking.Packets.Outgoing;

namespace AlloyClient.Networking.Packets.Incoming;

public class TradeRequested : IncomingPacket<TradeRequested> {
    public string Name;

    public override PacketId PacketId => PacketId.TradeRequested;

    public override void Reset() {
        Name = null;
    }

    public override void Read(ref SpanReader reader) {
        Name = reader.ReadUTF();
    }

    public override void Handle() {
        var name = Name; // the packet is reused before it's answered
        if (Settings.TradePopup) {
            InteractPanel.AddOverride.Dispatch(new RequestPanel($"{name} wants to trade with you", () => {
                var packet = RequestTrade.CreatePacket();
                packet.Name = name;
                Client.QueuePacket(packet);
            }));
        }

        Player.AddServerLine($"{name} wants to trade with you. Type \"/trade {name}\" to trade.");
    }

    public override string ToString() {
        return $"Name: {Name}";
    }
}