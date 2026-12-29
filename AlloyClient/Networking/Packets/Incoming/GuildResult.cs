using AlloyClient.Game.Components;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Frames;

namespace AlloyClient.Networking.Packets.Incoming;

public class GuildResult : IncomingPacket<GuildResult> {
    public bool Success;
    public string Text;

    public override PacketId PacketId => PacketId.GuildResult;

    public override void Reset() {
        Success = false;
        Text = null;
    }

    public override void Read(ref SpanReader reader) {
        Success = reader.ReadBoolean();
        Text = reader.ReadUTF();
    }

    // The rest of what happens to the guild comes from our stats
    public override void Handle() {
        if (CreateGuildFrame.Current is { } frame) {
            frame.OnResult(Success, Text);
        } else if (GuildChronicleView.Current is { } chronicle) {
            chronicle.OnResult(Success, Text);
        } else if (!Success) {
            Player.AddErrorLine(Text);
        }
    }

    public override string ToString() {
        return $"Success: {Success}, Text: {Text}";
    }
}