using AlloyClient.Game;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;
using AlloyClient.Networking.Enums;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.ParticleEffects;

namespace AlloyClient.Networking.Packets.Incoming;

public class ShowEffect : IncomingPacket<ShowEffect> {
    public EffectType EffectType;
    public int TargetObjectId;
    public Position Pos1;
    public Position Pos2;
    public ARGB Color;
    public int Duration;

    public override PacketId PacketId => PacketId.ShowEffect;

    public override void Reset() {
        EffectType = default;
        TargetObjectId = 0;
        Pos1.Reset();
        Pos2.Reset();
        Color.Reset();
        Duration = 0;
    }

    public override void Read(ref SpanReader reader) {
        EffectType = (EffectType)reader.ReadByte();

        switch (EffectType) {
            case EffectType.Heal:
                TargetObjectId = reader.ReadInt32();
                Color.Read(ref reader);
                break;
            case EffectType.Teleport:
                Pos1.Read(ref reader);
                break;
            case EffectType.Stream:
                Pos1.Read(ref reader);
                Pos2.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.Throw:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Color.Read(ref reader);
                Duration = reader.ReadInt32();
                break;
            case EffectType.Nova:
                TargetObjectId = reader.ReadInt32();
                Color.Read(ref reader);
                Pos1.Read(ref reader);
                break;
            case EffectType.Poison:
                TargetObjectId = reader.ReadInt32();
                Color.Read(ref reader);
                break;
            case EffectType.Trail:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.Burst:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Pos2.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.Flow:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.Trap:
                TargetObjectId = reader.ReadInt32();
                Color.Read(ref reader);
                break;
            case EffectType.Lightning:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.Collapse:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Pos2.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.ConeBlast:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Color.Read(ref reader);
                break;
            case EffectType.Earthquake:
                Pos1.Read(ref reader);
                break;
            case EffectType.Flashing:
                TargetObjectId = reader.ReadInt32();
                Color.Read(ref reader);
                break;
            case EffectType.ObjectToss:
                TargetObjectId = reader.ReadInt32();
                Pos1.Read(ref reader);
                Pos2.Read(ref reader);
                break;
            case EffectType.Inspired:
                TargetObjectId = reader.ReadInt32();
                Color.Read(ref reader);
                Pos1.Read(ref reader);
                break;
            case EffectType.FadeToBlack:
                break;
            default:
                return;
        }
    }

    public override void Handle() {
        Map.Entities.TryGetValue(TargetObjectId, out var target);
        var color = Color.Rgb;
        var pos1 = new Vector2(Pos1.X, Pos1.Y);
        var pos2 = new Vector2(Pos2.X, Pos2.Y);

        switch (EffectType) {
            // These only need positions
            case EffectType.Teleport:
                Map.AddParticleEffect(RisingEffect.Teleport(pos1));
                return;
            case EffectType.Stream:
                Map.AddParticleEffect(new StreamEffect(pos1, pos2, color));
                return;
            case EffectType.Burst: // pos2 is on the edge
                WorldEffects.Burst(pos1, Vector2.Distance(pos1, pos2), color);
                return;
            case EffectType.Collapse:
                WorldEffects.Collapse(pos1, Vector2.Distance(pos1, pos2), color);
                return;
            case EffectType.ObjectToss: // from pos2 to pos1
                GetThrow(target, out var throwColor, out var throwTime);
                Map.AddParticleEffect(new ThrowEffect(pos2, pos1, throwColor, throwTime));
                return;
            case EffectType.Earthquake:
                Camera.StartShake();
                return;
        }

        if (target == null) {
            return;
        }

        switch (EffectType) {
            case EffectType.Heal:
                Map.AddParticleEffect(RisingEffect.Heal(target, color));
                break;
            case EffectType.Throw:
                Map.AddParticleEffect(new ThrowEffect(target.Position, pos1, color, Duration > 0 ? Duration : ThrowEffect.DefaultLifetime));
                break;
            case EffectType.Nova: // the radius is where a position would be
                WorldEffects.Nova(target.Position, Pos1.X, color);
                break;
            case EffectType.Poison:
                WorldEffects.Poison(target.Position, color);
                break;
            case EffectType.Trail:
                WorldEffects.Line(target.Position, pos1, color);
                break;
            case EffectType.Flow:
                Map.AddParticleEffect(new FlowEffect(pos1, target, color));
                break;
            case EffectType.Trap:
                Map.AddParticleEffect(new RingEffect(target, 1f, color));
                break;
            case EffectType.Lightning:
                WorldEffects.Lightning(target.Position, pos1, color);
                break;
            case EffectType.ConeBlast:
                WorldEffects.ConeBlast(target.Position, pos1, color);
                break;
            case EffectType.Flashing:
                target.SetFlash(color, 0.5f, 3);
                break;
            case EffectType.Inspired: // the radius is where a position would be
                Map.AddParticleEffect(new InspireEffect(target));
                Map.AddParticleEffect(new MusicNotesEffect(target, Pos1.X));
                target.SetFlash(color, 1f, 1);
                break;
        }
    }

    // The server only sends who threw it, the rest comes from their ability item
    private static void GetThrow(Entity owner, out uint color, out int lifetime) {
        color = 0xFFFFFF;
        lifetime = ThrowEffect.DefaultLifetime;

        var item = (owner as Player)?.Equipment[ItemUse.AbilitySlot];
        if (item == null) {
            return;
        }

        foreach (var effect in item.ActivateEffects) {
            if (effect.Effect is not ("PoisonGrenade" or "Trap" or "ObjectToss")) {
                continue;
            }

            color = effect.Color ?? color;
            lifetime = effect.ThrowTimeMS;
            return;
        }
    }

    public override string ToString() {
        return $"EffectType: {EffectType}, TargetObjectId: {TargetObjectId}, Pos1: {Pos1}, Pos2: {Pos2}, Color: {Color}";
    }
}