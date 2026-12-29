using AlloyClient.Game;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Ui.Chat;

namespace AlloyClient.Networking.Packets.Incoming;

public class Text : IncomingPacket<Text> {
    public string Name;
    public int ObjectId;
    public int NumStars;
    public byte BubbleTime;
    public string Recipient;
    public string Txt;
    public uint NameColor; // 0 = default
    public uint TextColor;

    public override PacketId PacketId => PacketId.Text;

    public override void Reset() {
        Name = null;
        ObjectId = 0;
        NumStars = 0;
        BubbleTime = 0;
        Recipient = null;
        Txt = null;
        NameColor = 0;
        TextColor = 0;
    }

    public override void Read(ref SpanReader reader) {
        Name = reader.ReadUTF();
        ObjectId = reader.ReadInt32();
        NumStars = reader.ReadInt32();
        BubbleTime = reader.ReadByte();
        Recipient = reader.ReadUTF();
        Txt = reader.ReadUTF();
        NameColor = reader.ReadUInt32();
        TextColor = reader.ReadUInt32();
    }

    // Everything that isn't said by a player has -1 stars
    private bool IsBelowStarRequirement() =>
        NumStars >= 0 && NumStars < Settings.ChatMinStars && ObjectId != Map.LocalPlayerId && Recipient?.StartsWith('*') != true;

    public override void Handle() {
        if (IsBelowStarRequirement()) {
            return;
        }

        ChatBox.AddChatLine.Dispatch(new ChatBoxLineData(Main.GetTime(), Name, NumStars, Recipient, Txt, NameColor, TextColor));

        if (BubbleTime > 0 && Settings.TextBubbles && Map.Entities.TryGetValue(ObjectId, out var en)) {
            ChatLayer.QueueSpeech(new SpeechData(en, Txt, Recipient, BubbleTime * 1000));
        }
    }

    public override string ToString() {
        return $"Name: {Name}, ObjectId: {ObjectId}, NumStars: {NumStars}, BubbleTime: {BubbleTime}, Recipient: {Recipient}, Txt: {Txt}";
    }
}