namespace AlloyClient.Networking.Packets.Outgoing;

/// <summary> Asks for everything that our character has done </summary>
public class RequestCharStats : OutgoingPacket<RequestCharStats> {
    public override PacketId PacketId => PacketId.RequestCharStats;

    public override void Reset() {
    }

    public override void Write(ref SpanWriter writer) {
    }

    public override string ToString() {
        return "";
    }
}
