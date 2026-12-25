namespace AlloyClient.Networking.Packets.Outgoing;

/// <summary> What the server should send about other players </summary>
public class OptionsChanged : OutgoingPacket<OptionsChanged> {

    public bool AllyDamage;
    public bool AllyEntities;
    public bool AllyNotifs;
    public bool AllyParticles;
    public bool AllyShots;

    public override PacketId PacketId => PacketId.OptionsChanged;

    public static void Send() {
        var packet = CreatePacket();
        packet.AllyDamage = Settings.AllyDamage;
        packet.AllyEntities = Settings.AllyEntities;
        packet.AllyNotifs = Settings.AllyNotifications;
        packet.AllyParticles = Settings.AllyParticles;
        packet.AllyShots = Settings.AllyShots;
        Client.QueuePacket(packet);
    }

    public override void Reset() {
        AllyDamage = false;
        AllyEntities = false;
        AllyNotifs = false;
        AllyParticles = false;
        AllyShots = false;
    }

    public override void Write(ref SpanWriter writer) {
        writer.Write(AllyDamage);
        writer.Write(AllyEntities);
        writer.Write(AllyNotifs);
        writer.Write(AllyParticles);
        writer.Write(AllyShots);
    }

    public override string ToString() {
        return $"AllyDamage: {AllyDamage}, AllyEntities: {AllyEntities}, AllyNotifs: {AllyNotifs}, AllyParticles: {AllyParticles}, AllyShots: {AllyShots}";
    }
}
