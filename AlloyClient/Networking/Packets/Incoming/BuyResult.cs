using AlloyClient.Display;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Dialogs;

namespace AlloyClient.Networking.Packets.Incoming;

public class BuyResult : IncomingPacket<BuyResult> {
    private const int Success = 0;
    private const int ErrorDialog = 1;

    public int Result;
    public string ResultString;

    public override PacketId PacketId => PacketId.BuyResult;

    public override void Reset() {
        Result = 0;
        ResultString = null;
    }

    public override void Read(ref SpanReader reader) {
        Result = reader.ReadInt32();
        ResultString = reader.ReadUTF();
    }

    public override void Handle() {
        switch (Result) {
            case Success:
                Player.AddServerLine(ResultString);
                Client.IsBuying = false;
                break;
            case ErrorDialog:
                // not before it's closed, the interact key still works behind it and every try would add another one
                DialogManager.Enqueue(new Dialog("Purchase Error", ResultString, new DialogOption("Ok", () => Client.IsBuying = false)));
                break;
            default:
                Player.AddErrorLine(ResultString);
                Client.IsBuying = false;
                break;
        }
    }

    public override string ToString() {
        return $"Result: {Result}, ResultString: {ResultString}";
    }
}