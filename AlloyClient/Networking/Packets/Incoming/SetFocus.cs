using AlloyClient.Game;

namespace AlloyClient.Networking.Packets.Incoming;

public class SetFocus : IncomingPacket<SetFocus> {
    public int ObjectId;
    public bool IsControlled;

    public override PacketId PacketId => PacketId.SetFocus;

    public override void Reset() {
        ObjectId = 0;
        IsControlled = false;
    }

    public override void Read(ref SpanReader reader) {
        ObjectId = reader.ReadInt32();
        IsControlled = reader.ReadBoolean();
    }

    public override void Handle() => CameraTarget.Set(ObjectId, IsControlled);

    public override string ToString() {
        return $"ObjectId: {ObjectId}, IsControlled: {IsControlled}";
    }
}
