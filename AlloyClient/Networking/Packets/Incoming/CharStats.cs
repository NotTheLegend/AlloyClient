using System.Xml.Linq;
using AlloyClient.Game.Components;

namespace AlloyClient.Networking.Packets.Incoming;

/// <summary> The answer to <see cref="Outgoing.RequestCharStats"/> </summary>
public class CharStats : IncomingPacket<CharStats> {
    public string Xml;

    public override PacketId PacketId => PacketId.CharStats;

    public override void Reset() {
        Xml = null;
    }

    public override void Read(ref SpanReader reader) {
        Xml = reader.ReadUTF();
    }

    public override void Handle() {
        CharacterStatsView.OnReceived.Dispatch(XElement.Parse(Xml));
    }

    public override string ToString() {
        return $"Xml: {Xml}";
    }
}
