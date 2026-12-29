using System.Collections.Generic;
using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Utils;

namespace AlloyClient.Game;

public static class PartyData {

    public const int MaxVisibleMembers = 6;

    private const int MaxDistance = 50 * 50;

    public static readonly HashSet<int> LockedPlayers = [];
    
    public static readonly HashSet<int> IgnoredPlayers = [];

    private static double _lastUpdateTime;

    private static readonly PartyInfo[] Members = new PartyInfo[1000];

    public static readonly ArraySegment<PartyInfo> PartyMembers = new(Members, 0, MaxVisibleMembers);

    private static readonly PartyComparison PartyComparer = new();

    public static void Clear() {
        LockedPlayers.Clear();
        IgnoredPlayers.Clear();
        Array.Clear(Members);
    }

    public static void Update(double time) {
        if (time < _lastUpdateTime + 500)
            return;
        
        if (Map.LocalPlayer == null)
            return;
        
        _lastUpdateTime = time;
        
        Array.Clear(Members);

        var localPosition = Map.LocalPlayer.Position;
        var i = 0;
        
        foreach (var player in Map.Players.Values) {
            if (i == Members.Length) {
                break;
            }

            if (player == Map.LocalPlayer) {
                continue;
            }
            
            Vector2.DistanceSquared(localPosition, player.Position, out var dist);
            if (dist < MaxDistance || player.Locked) {
                Members[i] = new PartyInfo(player, player.Locked, dist, player.ObjectId);
                i++;
            }
        }
        
        Array.Sort(Members, 0, i, PartyComparer);
    }

    public static void SetData(int id, int[] list) {
        var set = id == 0 ? LockedPlayers : IgnoredPlayers;
        set.Clear();
        set.UnionWith(list);
        _lastUpdateTime = int.MinValue;

        foreach (var player in Map.Players.Values) {
            player.Locked = LockedPlayers.Contains(player.AccountId);
            player.Ignored = IgnoredPlayers.Contains(player.AccountId);
        }
    }

    public static void LockPlayer(Player player) {
        player.Locked = true;
        _lastUpdateTime = int.MinValue;
        LockedPlayers.Add(player.AccountId);

        var pkt = EditAccountList.CreatePacket();
        pkt.AccountListId = 0;
        pkt.Add = true;
        pkt.ObjectId = player.ObjectId;
        
        Client.QueuePacket(pkt);
    }
    
    public static void UnlockPlayer(Player player) {
        player.Locked = false;
        _lastUpdateTime = int.MinValue;
        LockedPlayers.Remove(player.AccountId);

        var pkt = EditAccountList.CreatePacket();
        pkt.AccountListId = 0;
        pkt.Add = false;
        pkt.ObjectId = player.ObjectId;
        
        Client.QueuePacket(pkt);
    }
    
    public static void IgnorePlayer(Player player) {
        player.Ignored = true;
        _lastUpdateTime = int.MinValue;
        IgnoredPlayers.Add(player.AccountId);

        var pkt = EditAccountList.CreatePacket();
        pkt.AccountListId = 1;
        pkt.Add = true;
        pkt.ObjectId = player.ObjectId;
        
        Client.QueuePacket(pkt);
    }
    
    public static void UnignorePlayer(Player player) {
        player.Ignored = false;
        _lastUpdateTime = int.MinValue;
        IgnoredPlayers.Remove(player.AccountId);

        var pkt = EditAccountList.CreatePacket();
        pkt.AccountListId = 1;
        pkt.Add = false;
        pkt.ObjectId = player.ObjectId;
        
        Client.QueuePacket(pkt);
    }

    public sealed record PartyInfo(Player Player, bool Locked = false, float Dist = float.MaxValue, int ObjectId = int.MaxValue);
    
    private class PartyComparison : IComparer<PartyInfo> {
        public int Compare(PartyInfo self, PartyInfo other) {
            if (self!.Locked != other!.Locked) {
                return self.Locked ? -1 : 1;
            }

            var order = self.Dist.CompareTo(other.Dist);
            return order != 0 ? order : self.ObjectId.CompareTo(other.ObjectId);
        }
    }
}