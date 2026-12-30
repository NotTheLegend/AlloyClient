namespace AlloyClient.Networking.Packets.Incoming;

public class SwitchMusic : IncomingPacket<SwitchMusic> {
    public string Music;

    public override PacketId PacketId => PacketId.SwitchMusic;

    public override void Reset() {
        Music = null;
    }

    public override void Read(ref SpanReader reader) {
        Music = reader.ReadUTF();
    }

    public override void Handle() => Audio.PlayMusic(Music);

    public override string ToString() {
        return $"Music: {Music}";
    }
}
