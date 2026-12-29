using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Networking.Structs.DataObjects;

namespace AlloyClient.Networking.Packets.Incoming;

public class TradeStart : IncomingPacket<TradeStart> {
    public TradeItem[] MyItems;
    public string YourName;
    public TradeItem[] YourItems;

    public override PacketId PacketId => PacketId.TradeStart;

    public override void Reset() {
        MyItems = null;
        YourName = null;
        YourItems = null;
    }

    public override void Read(ref SpanReader reader) {
        MyItems = new TradeItem[reader.ReadInt16()];

        for (var i = 0; i < MyItems.Length; i++) {
            MyItems[i].Read(ref reader);
        }

        YourName = reader.ReadUTF();

        YourItems = new TradeItem[reader.ReadInt16()];

        for (var i = 0; i < YourItems.Length; i++) {
            YourItems[i].Read(ref reader);
        }
    }

    public override void Handle() {
        HudView.ShowTrade.Dispatch(new TradePanel(MyItems, YourName, YourItems));
    }

    public override string ToString() {
        return $"MyItems: {MyItems}, YourName: {YourName}, YourItems: {YourItems}";
    }
}