using System.Collections.Generic;
using AlloyClient.Game;

namespace AlloyClient.Networking.Packets.Incoming;

public class PlaySound : IncomingPacket<PlaySound> {
    public int OwnerId;
    public int SoundId;

    public override PacketId PacketId => PacketId.PlaySound;

    public override void Reset() {
        OwnerId = 0;
        SoundId = 0;
    }

    public override void Read(ref SpanReader reader) {
        OwnerId = reader.ReadInt32();
        SoundId = reader.ReadByte();
    }

    public override void Handle() {
        if (Map.Entities.TryGetValue(OwnerId, out var owner)) {
            Audio.PlayEffect(owner.Properties.Sounds.GetValueOrDefault(SoundId));
        }
    }

    public override string ToString() {
        return $"OwnerId: {OwnerId}, SoundId: {SoundId}";
    }
}