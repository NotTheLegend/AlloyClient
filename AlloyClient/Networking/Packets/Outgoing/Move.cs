using System.Collections.Generic;
using AlloyClient.Networking.Structs.DataObjects;

namespace AlloyClient.Networking.Packets.Outgoing;

// Only sent by the PlayerTimeline
public class Move : OutgoingPacket<Move> {

    public int TickId;
    public List<TimedPosition> Volleys;
    public List<TimedPosition> Samples;

    public override PacketId PacketId => PacketId.Move;

    public override void Reset() {
        TickId = 0;
        Volleys = null;
        Samples = null;
    }

    public override void Write(ref SpanWriter writer) {
        writer.Write(TickId);
        WriteList(ref writer, Volleys);
        WriteList(ref writer, Samples);
    }

    private static void WriteList(ref SpanWriter writer, List<TimedPosition> list) {
        writer.Write((ushort)list.Count);
        foreach (var position in list) {
            position.Write(ref writer);
        }
    }

    public override string ToString() {
        return $"TickId: {TickId}, Volleys: {Volleys?.Count}, Samples: {Samples?.Count}";
    }
}