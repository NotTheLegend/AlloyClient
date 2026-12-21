using System.Linq;
using System.Xml.Linq;

namespace AlloyClient.Data;

public sealed class ServerListData(XElement xml) : IGlobalData {

    public readonly ServerItem[] ServerList = xml.Elements("Server").Select(s => new ServerItem(s)).ToArray();
    
    public static ServerItem[] GetAvailable() {
        if (!GlobalData.TryGet<ServerListData>(out var data)) {
            return [];
        }

        var admin = GlobalData.TryGet<AccountData>(out var account) && account.Admin;
        return data.ServerList.Where(s => admin || !s.AdminOnly).ToArray();
    }

    public static ushort GetSelectedPort() {
        ushort port = Settings.SelectedGameServerPort;
        var fallback = port == 0 ? Settings.GameServerPort : port;
        var servers = GetAvailable();
        if (servers.Any(s => s.Port == port)) {
            return port; // the saved server is listed
        }

        var best = servers.MinBy(s => s.IsFull ? 2 : s.IsCrowded ? 1 : 0); // best server
        return best == null ? fallback : (ushort)best.Port;
    }
    
}

public sealed class ServerItem(XElement xml) {
    
    public readonly string Name = xml.GetValue("Name", "");

    public readonly string Dns = xml.GetValue("DNS", "");

    public readonly int Port = xml.GetValue("Port", 2050);

    public readonly int Players = xml.GetValue("Players", 0);

    public readonly int MaxPlayers = xml.GetValue("MaxPlayers", 0);

    public readonly bool AdminOnly = xml.GetValue("AdminOnly", false);

    public bool IsFull => Players >= MaxPlayers;

    public bool IsCrowded => Players >= MaxPlayers * 0.66f;
}