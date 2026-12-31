using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using AlloyClient.Data;
using AlloyClient.Logging;
using AlloyClient.Networking.Packets;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Utils;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Networking;

public enum ConnectionState {
    Disconnected,
    Connected
}

public static class Client {
    public const int RECV_BUFFER_SIZE = 0x40000;
    public const int SEND_BUFFER_SIZE = 0x10000;

    // Same as the server's
    private const int NexusId = -1;
    private const int TestMapId = -2;

    public static readonly ILogger Logger = ILogger.CreateLogger(nameof(Client));

    private static readonly ConcurrentQueue<IIncomingPacket> IncomingQueue = new();

    public static ConnectionState State;

    public static bool IsReconnecting;

    public static bool IsBuying; // waiting for the BuyResult

    public static bool IsDisconnected { get; private set; }

    public static string DisconnectReason { get; set; } // to show to the player, null if it was on purpose

    private static readonly SocketAsyncEventArgs _receiveSAEA;
    private static readonly SocketReceiveState _receiveState;
    private static readonly SocketAsyncEventArgs _sendSAEA;
    private static readonly SocketSendState _sendState;

    private static Socket _socket;
    private static TcpClient _tcp;

    static Client() {
        _sendState = new SocketSendState();
        _receiveState = new SocketReceiveState();

        _sendSAEA = new SocketAsyncEventArgs();
        _sendSAEA.Completed += ProcessSend;

        _receiveSAEA = new SocketAsyncEventArgs();
        _receiveSAEA.Completed += ProcessReceive;
    }

    private static void Reset() {
        _sendState.Reset();
        _receiveState.Reset();
    }

    /// <param name="testMap"> A .jm map from the editor, to enter it instead of the usual world. Null for that one </param>
    public static async void Connect(string ip, ushort port, string testMap = null) {
        IsDisconnected = false;
        DisconnectReason = null;
        Reset();

        while (IncomingQueue.TryDequeue(out var pkt)) {
            pkt.ReturnPacket();
        }

        var tcp = _tcp = new TcpClient();
        tcp.NoDelay = true;

        Logger.Log(LogLevel.Information, $"Connecting to {ip}:{port}...");

        while (true) {
            try {
                await tcp.ConnectAsync(ip, port);
                break;
            } catch (SocketException e) {
                if (IsDisconnected || tcp != _tcp) { // left or joined again since
                    return;
                }

                if (e.SocketErrorCode == SocketError.ConnectionRefused) {
                    Logger.Log(LogLevel.Warning, "Failed to connect to server. Retrying...");

                    await Task.Delay(1000);
                    continue;
                }

                Logger.Log(LogLevel.Error, e.ToString());
                DisconnectReason = $"Unable to connect to the server: {e.Message}";
                IsDisconnected = true;
                return;
            }
        }

        _socket = _tcp.Client;
        if (_socket == null) {
            return;
        }

        State = ConnectionState.Connected;

        Logger.Log(LogLevel.Information, "Connected to server.");

        SendHello(testMap);

        Task.Run(ReceiveLoop);
    }

    private static void ReceiveLoop() {
        while (true) {
            if (State == ConnectionState.Disconnected || !_socket.Connected) {
                Disconnect("The connection to the server was lost.");
                return;
            }

            _receiveState.PrepareSAEA(_receiveSAEA);

            if (_socket.ReceiveAsync(_receiveSAEA))
                break;

            if (!HandleReceive(_receiveSAEA))
                break;
        }
    }

    private static void ProcessReceive(object sender, SocketAsyncEventArgs args) {
        if (HandleReceive(args))
            ReceiveLoop();
    }

    private static bool HandleReceive(SocketAsyncEventArgs args) {
        if (State == ConnectionState.Disconnected || !_socket.Connected) {
            Disconnect("The connection to the server was lost.");
            return false;
        }

        // Check for any errors during the operation
        var error = args.SocketError;
        if (error != SocketError.Success && error != SocketError.IOPending) {
            Disconnect($"The connection to the server was lost ({error}).");
            return false;
        }

        if (args.BytesTransferred == 0) {
            Disconnect("The server closed the connection.");
            return false;
        }

        _receiveState.OnDataReceived(args.BytesTransferred);

        try {
            ReadPackets();
        } catch (InvalidDataException ex) { // There's no way to tell where the next packet starts
            Logger.Log(LogLevel.Error, ex.Message);
            Disconnect(ex.Message);
            return false;
        }

        return true;
    }

    private static void ReadPackets() {
        while (_receiveState.PacketReady()) {
            var pktId = (PacketId) _receiveState.ReadPacket(out var rdr);
            try {
                // Logger.Debug($"RECEIVING {pktId}");
                var pkt = PacketUtils.CreateIncomingPacket(pktId);
                pkt.Read(ref rdr);
                IncomingQueue.Enqueue(pkt);
            } catch (Exception ex) {
                Logger.Log(LogLevel.Error, $"Error handling message {pktId}: {ex.Message}");
            }
        }
    }

    public static void HandleIncomingPackets() {
        if (IncomingQueue.IsEmpty) {
            return;
        }

        using var _ = AlloyTrace.Measure(ClientEvents.ReceivePackets);
        while (IncomingQueue.TryDequeue(out var packet)) {
            PacketLogger.LogPacket(packet);

            packet.Handle();
            packet.ReturnPacket();
        }
    }

    public static void SendPendingPackets() {
        if (State == ConnectionState.Disconnected || !_socket.Connected) {
            return;
        }

        if (!_sendState.TryBeginSend(_sendSAEA))
            return;

        using var _ = AlloyTrace.Measure(ClientEvents.SendPackets);
        if (!_socket.SendAsync(_sendSAEA))
            ProcessSend(null, _sendSAEA);
    }

    private static void ProcessSend(object sender, SocketAsyncEventArgs args) {
        while (true) {
            if (State == ConnectionState.Disconnected) {
                Disconnect("The connection to the server was lost.");
                break;
            }

            if (args.SocketError != SocketError.Success) {
                Disconnect($"The connection to the server was lost ({args.SocketError}).");
                break;
            }

            if (!_sendState.OnDataSent(args)) {
                break;
            }

            if (_socket.SendAsync(_sendSAEA)) { // continues here once it's done
                break;
            }
        }
    }

    public static void QueuePacket(IOutgoingPacket pkt) {
        if (pkt.PacketId == PacketId.Unknown)
            return;

        lock (_sendState) {
            _sendState.WritePacket(pkt, (byte) pkt.PacketId);
            // Logger.Debug($"SENDING {pkt.PacketId}");
        }
    }

    public static void Disconnect(string message = null) {
        if (State != ConnectionState.Disconnected) {
            DisconnectReason = message; // only the first one, closing the socket causes more
            State = ConnectionState.Disconnected;

            _tcp?.Close();
            _socket?.Close();

            Logger.Log(LogLevel.Information, $"Disconnecting client {(message != null ? $"({message})" : "")}");
        }

        IsDisconnected = true;
    }

    private static void SendHello(string testMap) {
        var login = GlobalData.Get<LoginData>();
        var hello = Hello.CreatePacket();
        hello.BuildVersion = Settings.BuildVersion;
        hello.GameId = testMap == null ? NexusId : TestMapId;
        hello.Username = login.Username;
        hello.Password = login.Password;
        hello.MapJSON = testMap ?? "";
        QueuePacket(hello);
    }
}