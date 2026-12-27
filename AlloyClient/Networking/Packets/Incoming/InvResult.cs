using AlloyClient.Game.Components.Hud.Inventory;

namespace AlloyClient.Networking.Packets.Incoming;

public class InvResult : IncomingPacket<InvResult> {
    public int Result;

    public override PacketId PacketId => PacketId.InvResult;

    public override void Reset() {
        Result = 0;
    }

    public override void Read(ref SpanReader reader) {
        Result = reader.ReadInt32();
    }

    public override void Handle() {
        if (Result != 0) { // temp fix for rejected swaps till server is more fleshed out
            ItemTile.RejectGuesses();
            Audio.PlayEffect("error");
        }
    }

    public override string ToString() {
        return $"Result: {Result}";
    }
}