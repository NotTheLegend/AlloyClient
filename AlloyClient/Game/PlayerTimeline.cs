using System.Collections.Generic;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;

namespace AlloyClient.Game;

/// <summary>
/// Tells the server when things are shown on this screen and where the player is. The server uses it to repeat the movement
/// of every enemy projectile, and decides by itself which ones hit the player. That only works if both sides calculate the
/// exact same thing: nothing here can depend on the frame rate, and any change has to be made on both
/// </summary>
public static class PlayerTimeline {

    private const int SampleIntervalMs = 16;
    private const int MaxSamples = 200; // when there are no ticks to send them with

    private static readonly List<TimedPosition> Samples = []; // of the player's position
    private static readonly List<TimedPosition> Volleys = []; // when and where each shot from an enemy started
    private static readonly List<PlayerHit> Hits = [];

    private static double _origin;
    private static int _tickId; // last one that was handled, they start at 1
    private static bool _isNewTick;
    private static TimedPosition? _lastSample;

    /// <summary> In ms, since the player entered the map </summary>
    public static double Time => Main.GetTime() - _origin;

    /// <summary> The server only knows about whole numbers </summary>
    public static int Now => (int)Time;

    public static void Reset() {
        Samples.Clear();
        Volleys.Clear();
        Hits.Clear();
        _origin = Main.GetTime();
        _tickId = 0;
        _isNewTick = false;
        _lastSample = null;
    }

    public static void OnTick(int tickId) {
        _tickId = tickId;
        _isNewTick = true;
    }

    /// <summary> Has to be called for every EnemyShoot, even if there's nothing to show. The server expects them in order </summary>
    public static void OnVolley(Vector2 startPosition) => Volleys.Add(new TimedPosition(Now, startPosition));

    public static void OnPlayerHit(int ownerId, ushort bulletId) {
        var hit = PlayerHit.CreatePacket();
        hit.ObjectId = ownerId;
        hit.BulletId = bulletId;
        Hits.Add(hit);
    }

    /// <summary> To be called every frame, after the player moves </summary>
    public static void Update() {
        if (_tickId == 0) {
            return;
        }

        if (!_isNewTick && _lastSample is { } last && Now - last.Time < SampleIntervalMs) {
            return;
        }

        TakeSample();
        if (_isNewTick || Hits.Count != 0 || Samples.Count >= MaxSamples) {
            Send();
        }
    }

    /// <summary> To be called when the server moves the player, before it changes position </summary>
    public static void OnTeleport(Vector2 position) {
        if (_tickId != 0) {
            TakeSample();
            Send();
        }

        Client.QueuePacket(GotoAck.CreatePacket());
        if (_lastSample is { } last) {
            _lastSample = last with { Position = position };
        }

        Map.OnPlayerTeleport(position);
    }

    private static void TakeSample() {
        var sample = new TimedPosition(Now, Map.LocalPlayer.Position);
        if (_lastSample is { } last && sample.Time <= last.Time) { // already took one, the server uses that time instead
            return;
        }

        Samples.Add(sample);
        Map.AdvanceProjectiles(_lastSample ?? sample, sample);
        _lastSample = sample;
    }

    private static void Send() {
        var move = Move.CreatePacket();
        move.TickId = _tickId;
        move.Volleys = Volleys;
        move.Samples = Samples;
        Client.QueuePacket(move); // writes it right away, so the lists can be used again

        foreach (var hit in Hits) { // the server only knows about these shots after the Move
            Client.QueuePacket(hit);
        }

        Samples.Clear();
        Volleys.Clear();
        Hits.Clear();
        _isNewTick = false;
    }
}
