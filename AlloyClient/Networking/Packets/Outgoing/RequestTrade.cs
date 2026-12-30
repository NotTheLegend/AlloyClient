namespace AlloyClient.Networking.Packets.Outgoing;

public class RequestTrade : OutgoingPacket<RequestTrade> {
    public string Name;

    public override PacketId PacketId => PacketId.TradeRequest;

    public override void Reset() {
        Name = string.Empty;
    }

    public override void Write(ref SpanWriter writer) {
        writer.WriteUTF(Name);
    }

    public override string ToString() {
        return $"Name: {Name}";
    }
}