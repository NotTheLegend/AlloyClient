using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Game.Objects;
using AlloyClient.Networking.Packets.Outgoing;

namespace AlloyClient.Networking.Packets.Incoming;

public class InvitedToGuild : IncomingPacket<InvitedToGuild> {
    public string Name;
    public string GuildName;

    public override PacketId PacketId => PacketId.InvitedToGuild;

    public override void Reset() {
        Name = null;
        GuildName = null;
    }

    public override void Read(ref SpanReader reader) {
        Name = reader.ReadUTF();
        GuildName = reader.ReadUTF();
    }

    public override void Handle() {
        var guildName = GuildName; // the packet is reused before it's answered
        if (Settings.GuildInvitePopup) {
            InteractPanel.AddOverride.Dispatch(new RequestPanel($"{Name} invited you to:\n{guildName}", () => {
                var packet = JoinGuild.CreatePacket();
                packet.GuildName = guildName;
                Client.QueuePacket(packet);
            }));
        }

        Player.AddServerLine($"You have been invited by {Name} to join the guild {guildName}. To join type \"/join {guildName}\"");
    }

    public override string ToString() {
        return $"Name: {Name}, GuildName: {GuildName}";
    }
}