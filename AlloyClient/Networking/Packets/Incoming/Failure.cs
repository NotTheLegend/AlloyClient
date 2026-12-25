using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Dialogs;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Networking.Packets.Incoming;

public class Failure : IncomingPacket<Failure> {
    private const int IncorrectVersion = 1;
    private const int ForceCloseGame = 2;
    private const int InvalidTeleportTarget = 3;

    public int ErrorId;
    public string ErrorDescription;

    public override PacketId PacketId => PacketId.Failure;

    public override void Reset() {
        ErrorId = 0;
        ErrorDescription = null;
    }

    public override void Read(ref SpanReader reader) {
        ErrorId = reader.ReadInt32();
        ErrorDescription = reader.ReadUTF();
    }

    public override void Handle() {
        Client.Logger.Log(LogLevel.Information, $"Error: {ErrorId} - {ErrorDescription}");

        switch (ErrorId) {
            case IncorrectVersion:
                DialogManager.Enqueue(new Dialog("Client Update Needed", $"Client version: {Settings.BuildVersion}\nServer version: {ErrorDescription}", new DialogOption("Ok")));
                Client.Disconnect(ErrorDescription);
                break;
            case ForceCloseGame:
                Player.AddErrorLine(ErrorDescription);
                Client.Disconnect(ErrorDescription);
                break;
            case InvalidTeleportTarget:
                Player.AddErrorLine(ErrorDescription);
                Map.LocalPlayer?.ResetTeleportCooldown();
                break;
            default:
                Player.AddErrorLine(ErrorDescription);
                break;
        }
    }

    public override string ToString() {
        return $"ErrorId: {ErrorId}, ErrorDescription: {ErrorDescription}";
    }
}