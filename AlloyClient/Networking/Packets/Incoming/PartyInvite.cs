using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Networking.Packets.Outgoing;

namespace AlloyClient.Networking.Packets.Incoming;

public class PartyInvite : IncomingPacket<PartyInvite> {
    public string Name;
    public int PartyId;

    public override PacketId PacketId => PacketId.PartyInvite;

    public override void Reset() {
        Name = null;
        PartyId = 0;
    }

    public override void Read(ref SpanReader reader) {
        Name = reader.ReadUTF();
        PartyId = reader.ReadInt32();
    }

    // The server also says it in the chat
    public override void Handle() {
        var partyId = PartyId; // the packet is reused before it's answered
        InteractPanel.AddOverride.Dispatch(new RequestPanel($"{Name} invited you to\na Party!", () => {
            var packet = PlayerText.CreatePacket();
            packet.Text = $"/paccept {partyId}";
            Client.QueuePacket(packet);
        }));
    }

    public override string ToString() {
        return $"Name: {Name}, PartyId: {PartyId}";
    }
}
