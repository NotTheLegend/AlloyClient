using AlloyClient.Game;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui.Character;

namespace AlloyClient.Networking.Packets.Incoming;

public class Notification : IncomingPacket<Notification> {
    public int ObjectId;
    public string Message;
    public ARGB Color;

    public override PacketId PacketId => PacketId.Notification;

    public override void Reset() {
        ObjectId = 0;
        Message = null;
        Color.Reset();
    }

    public override void Read(ref SpanReader reader) {
        ObjectId = reader.ReadInt32();
        Message = reader.ReadUTF();
        Color.Read(ref reader);
    }

    public override void Handle() {
        if (Map.Entities.TryGetValue(ObjectId, out var entity)) {
            NotificationLayer.AddNotification(entity, Message, Color.Rgb);
        }
    }

    public override string ToString() {
        return $"ObjectId: {ObjectId}, Message: {Message}, Color: {Color}";
    }
}