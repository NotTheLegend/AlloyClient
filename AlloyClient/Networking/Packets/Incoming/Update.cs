using System.Collections.Concurrent;
using System.Collections.Generic;
using AlloyClient.Assets.Libraries;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Utils;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Networking.Packets.Incoming;

public class Update : IncomingPacket<Update> {
    
    private const int StartingStats = 1024;
    private const int MaxKeptStats = 16384;

    public override PacketId PacketId => PacketId.Update;
    
    // Not shared, the network thread can be reading the next packet while this one is being handled
    private TileDef[]  _tilesBuffer   = new TileDef[256];
    private ObjectDef[] _newObjsBuffer = new ObjectDef[256];
    private (int Id, bool Died)[] _dropsBuffer = new (int, bool)[256];
    private StatData[]  _statsPool     = new StatData[StartingStats];

    public int TileCount;
    public int NewObjCount;
    public int DropCount;

    public TileDef[]  Tiles   => _tilesBuffer;
    public ObjectDef[] NewObjs => _newObjsBuffer;
    public (int Id, bool Died)[] Drops => _dropsBuffer;

    public override void Reset() {
        TileCount = NewObjCount = DropCount = 0;

        // Entering a world full of players takes megabytes, it's not needed after that
        if (_statsPool.Length > MaxKeptStats) {
            _statsPool = new StatData[StartingStats];
        }
    }

    public override void Read(ref SpanReader reader) {
        ObjectDef.StatsPool = _statsPool; // Only used while reading
        ObjectDef.StatsPoolIndex = 0;
        
        TileCount = reader.ReadInt16();
        EnsureCapacity(ref _tilesBuffer, TileCount);
        for (int i = 0; i < TileCount; i++)
            _tilesBuffer[i].Read(ref reader);

        NewObjCount = reader.ReadInt16();
        EnsureCapacity(ref _newObjsBuffer, NewObjCount);
        for (int i = 0; i < NewObjCount; i++)
            _newObjsBuffer[i].Read(ref reader);
        _statsPool = ObjectDef.StatsPool; // It may have grown

        DropCount = reader.ReadInt16();
        EnsureCapacity(ref _dropsBuffer, DropCount);
        for (int i = 0; i < DropCount; i++) {
            _dropsBuffer[i] = (reader.ReadInt32(), reader.ReadBoolean());
        }
    }
    
    private static void EnsureCapacity<T>(ref T[] array, int needed) {
        if (array.Length < needed)
            array = new T[needed * 2]; // double to avoid frequent resizes
    }

    public override void Handle() {
        Client.QueuePacket(UpdateAck.CreatePacket());

        for (int i = 0; i < TileCount; i++)
            Map.SetTileData(Tiles[i].X, Tiles[i].Y, Tiles[i].Type);

        for (int i = 0; i < NewObjCount; i++) {
            var newObj = NewObjs[i];

            if (!ObjectLibrary.TypeToObjectProps.TryGetValue(newObj.ObjectType, out var props)) {
                Client.Logger.Log(LogLevel.Warning, $"[Update] Unable to parse props for id: {newObj.ObjectType:x4}");
                props = ObjectLibrary.TypeToObjectProps[0x600]; //Pirate Placeholder
            }

            var entity = Entity.Create(props);
            entity.Init(newObj.Id, props.ObjectType, props); // the placeholder's when the type is unknown
            
            Map.AddEntity(entity, newObj.Position);

            entity.SetPos(newObj.Position.X, newObj.Position.Y);

            entity.UpdateStats(_statsPool, newObj.StatOffset, newObj.StatCount);

            if (newObj.Id == Map.LocalPlayerId) {
                Map.OnLocalPlayerCreated(entity);
                OptionsChanged.Send();
            }
        }

        for (int i = 0; i < DropCount; i++) {
            Map.Entities.GetValueOrDefault(Drops[i].Id)?.OnDropped(Drops[i].Died);
            Map.RemoveEntity(Drops[i].Id);
        }
    }

    public override string ToString() {
        return $"Tiles: {Tiles}, NewObjs: {NewObjs}, Drops: {Drops}";
    }
}