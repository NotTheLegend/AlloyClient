using AlloyClient.Assets.Libraries;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Logging;
using AlloyClient.Networking.Structs.DataObjects;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Networking.Packets.Incoming;

public class ServerPlayerShoot : IncomingPacket<ServerPlayerShoot> {

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(ServerPlayerShoot));

    public byte BulletId;
    public int OwnerId;
    public int ContainerType;
    public Position StartingPos;
    public float Angle;
    public short Damage;

    public override PacketId PacketId => PacketId.ServerPlayerShoot;

    public override void Reset() {
        BulletId = 0;
        OwnerId = 0;
        ContainerType = 0;
        StartingPos.Reset();
        Angle = 0;
        Damage = 0;
    }

    public override void Read(ref SpanReader reader) {
        BulletId = reader.ReadByte();
        OwnerId = reader.ReadInt32();
        ContainerType = reader.ReadInt32();
        StartingPos.Read(ref reader);
        Angle = reader.ReadSingle();
        Damage = reader.ReadInt16();
    }

    // Shots from abilities. We report what ours hit, like with the ones from weapons
    public override void Handle() {
        if (!Map.Players.TryGetValue(OwnerId, out var owner)) {
            return;
        }

        if (!ObjectLibrary.TypeToObjectProps.TryGetValue((ushort)ContainerType, out var container) ||
            !container.Projectiles.TryGetValue(0, out var projProps) ||
            !ObjectLibrary.IdToObjectType.TryGetValue(projProps.ObjectId, out var projType)) {
            Logger.Log(LogLevel.Error, $"Projectile not found for 0x{ContainerType:x4}");
            return;
        }

        var proj = ObjectPools.Projectiles.Pop();
        proj.Reset((ushort)(Player.MaxProjectiles + BulletId), Damage, Angle, owner, ObjectLibrary.TypeToObjectProps[projType], projProps, null, new Vector2(StartingPos.X, StartingPos.Y));
        Map.AddProjectile(proj);
    }

    public override string ToString() {
        return $"BulletId: {BulletId}, OwnerId: {OwnerId}, ContainerType: {ContainerType}, StartingPos: {StartingPos}, Angle: {Angle}, Damage: {Damage}";
    }
}