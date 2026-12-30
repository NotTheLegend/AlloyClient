using AlloyClient.Game.Components.Hud;

namespace AlloyClient.Networking.Packets.Incoming;

public class GlobalNotification : IncomingPacket<GlobalNotification> {
    public int Type;
    public string Text;

    public override PacketId PacketId => PacketId.GlobalNotification;

    public override void Reset() {
        Type = 0;
        Text = null;
    }

    public override void Read(ref SpanReader reader) {
        Type = reader.ReadInt32();
        Text = reader.ReadUTF();
    }

    // Only used for the keys of a dungeon, the text says which one was found
    public override void Handle() {
        KeysView.OnKeyFound.Dispatch(Text);
    }

    public override string ToString() {
        return $"Type: {Type}, Text: {Text}";
    }
}