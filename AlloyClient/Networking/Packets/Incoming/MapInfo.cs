using AlloyClient.Data;
using AlloyClient.Game;
using AlloyClient.Networking.Packets.Outgoing;

namespace AlloyClient.Networking.Packets.Incoming;

public class MapInfo : IncomingPacket<MapInfo> {
    public int Width;
    public int Height;
    public string Name;
    public string DisplayName;
    public int Difficulty;
    public uint Seed;
    public int Background;
    public bool AllowPlayerTeleport;
    public bool ShowDisplays;
    public string Music;

    public override PacketId PacketId => PacketId.MapInfo;

    public override void Reset() {
        Width = 0;
        Height = 0;
        Name = null;
        DisplayName = null;
        Difficulty = 0;
        Seed = 0;
        Background = 0;
        AllowPlayerTeleport = false;
        ShowDisplays = false;
        Music = null;
    }

    public override void Read(ref SpanReader reader) {
        Width = reader.ReadInt32();
        Height = reader.ReadInt32();
        Name = reader.ReadUTF();
        DisplayName = reader.ReadUTF();
        Difficulty = reader.ReadInt32();
        Seed = reader.ReadUInt32();
        Background = reader.ReadInt32();
        AllowPlayerTeleport = reader.ReadBoolean();
        ShowDisplays = reader.ReadBoolean();
        Music = reader.ReadUTF();
    }

    public override void Handle() {
        GameScreen.GameSprite.OnNewMap(this); // needs the player from the last one
        Map.Reset();

        Map.InitMap(Width, Height, Name, DisplayName, Difficulty, Seed, Background,
            AllowPlayerTeleport, ShowDisplays);

        Audio.PlayMusic(Music);
        LoadOrCreate();

        Client.IsReconnecting = false;
        Client.IsBuying = false;
    }

    private static void LoadOrCreate() {
        if (GlobalData.CharacterType > 0) {
            var create = Create.CreatePacket();
            create.ClassType = GlobalData.CharacterType;
            create.SkinType = GlobalData.SkinType;
            Client.QueuePacket(create);

            GlobalData.CharacterType = 0;
            GlobalData.SkinType = 0;
            return;
        }
        
        var load = Load.CreatePacket();
        load.CharId = GlobalData.SelectedCharacterId;
        Client.QueuePacket(load);
    }

    public override string ToString() {
        return $"Width: {Width}, Height: {Height}, Name: {Name}, DisplayName: {DisplayName}, Difficulty: {Difficulty}, Seed: {Seed}, Background: {Background}, AllowPlayerTeleport: {AllowPlayerTeleport}, ShowDisplays: {ShowDisplays}, Music: {Music}";
    }
}