using AlloyClient.Game;
using AlloyClient.Networking.Structs.DataObjects;

namespace AlloyClient.Networking.Packets.Incoming;

public class Goto : IncomingPacket<Goto> {
    public int ObjectId;
    public Position Pos;

    public override PacketId PacketId => PacketId.Goto;

    public override void Reset() {
        ObjectId = 0;
        Pos.Reset();
    }

    public override void Read(ref SpanReader reader) {
        ObjectId = reader.ReadInt32();
        Pos.Read(ref reader);
    }

    public override void Handle() {
        if (Map.LocalPlayer == null || ObjectId != Map.LocalPlayer.ObjectId) {
            return;
        }

        PlayerTimeline.OnTeleport(new Vector2(Pos.X, Pos.Y)); // also tells the server
        Map.LocalPlayer.MoveTo(Pos.X, Pos.Y);
    }

    public override string ToString() {
        return $"ObjectId: {ObjectId}, Pos: {Pos}";
    }
}