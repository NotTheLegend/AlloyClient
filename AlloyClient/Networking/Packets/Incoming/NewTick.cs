using AlloyClient.Game;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Utils;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Networking.Packets.Incoming;

public class NewTick : IncomingPacket<NewTick> {
    
    public override PacketId PacketId => PacketId.NewTick;
    
    // Not shared, the network thread can be reading the next packet while this one is being handled
    private ObjectStats[] _statsBuffer = new ObjectStats[256];
    private StatData[] _statsPool = new StatData[1024];
    public int TickId;
    public int ObjectStatsCount;
    public ObjectStats[] ObjectStats => _statsBuffer;

    public override void Reset() {
        TickId = 0;
        ObjectStatsCount = 0;
    }

    public override void Read(ref SpanReader reader) {
        Structs.DataObjects.ObjectStats.StatsPool = _statsPool; // Only used while reading
        Structs.DataObjects.ObjectStats.StatsPoolIndex = 0;
        
        TickId = reader.ReadInt32();
        ObjectStatsCount = reader.ReadInt16();
        EnsureCapacity(ref _statsBuffer, ObjectStatsCount);
        for (int i = 0; i < ObjectStatsCount; i++)
            _statsBuffer[i].Read(ref reader);
        _statsPool = Structs.DataObjects.ObjectStats.StatsPool; // It may have grown
    }

    private static void EnsureCapacity<T>(ref T[] array, int needed) {
        if (array.Length < needed)
            array = new T[needed * 2];
    }

    public override void Handle() {
        PlayerTimeline.OnTick(TickId);
        Map.LocalPlayer?.OnMove();

        for (int i = 0; i < ObjectStatsCount; i++)
            ProcessObjectStats(_statsBuffer[i]);
    }

    private void ProcessObjectStats(ObjectStats stats) {
        if (!Map.Entities.TryGetValue(stats.Id, out var en)) {
            Client.Logger.Log(LogLevel.Warning, $"[NewTick] Unable to lookup id: {stats.Id}");
            return;
        }
        en.UpdateStats(_statsPool, stats.StatOffset, stats.StatCount);

        en.OnTickPosition(new Vector2(stats.Position.X, stats.Position.Y));
    }

    public override string ToString() {
        return $"TickId: {TickId}, ObjectStats: {ObjectStats}";
    }
}