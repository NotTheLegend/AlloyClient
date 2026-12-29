using AlloyClient.Assets.Libraries;
using AlloyClient.Game;
using AlloyClient.Game.Objects;

namespace AlloyClient.Networking.Packets.Incoming;

/// <summary> Someone else's weapon. We only show it, the server takes care of what it hits </summary>
public class AllyShoot : IncomingPacket<AllyShoot> {

    public ushort BulletId;
    public int OwnerId;
    public ushort ContainerType;
    public float Angle; // in radians
    public short Damage;
    public bool IsInspired;

    public override PacketId PacketId => PacketId.AllyShoot;

    public override void Reset() {
        BulletId = 0;
        OwnerId = 0;
        ContainerType = 0;
        Angle = 0;
        Damage = 0;
        IsInspired = false;
    }

    public override void Read(ref SpanReader reader) {
        BulletId = reader.ReadUInt16();
        OwnerId = reader.ReadInt32();
        ContainerType = reader.ReadUInt16();
        Angle = reader.ReadSingle();
        Damage = reader.ReadInt16();
        IsInspired = reader.ReadBoolean();
    }

    public override void Handle() {
        if (Settings.AllyShots && Map.Players.TryGetValue(OwnerId, out var owner) && ObjectLibrary.GetItem(ContainerType) is { } item) {
            owner.ShowShot(item, BulletId, Angle, Damage, IsInspired);
        }
    }

    public override string ToString() {
        return $"OwnerId: {OwnerId}, BulletId: {BulletId}, ContainerType: {ContainerType}, Angle: {Angle}, Damage: {Damage}, IsInspired: {IsInspired}";
    }
}
