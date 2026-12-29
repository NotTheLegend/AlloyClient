using System.Collections.Generic;
using AlloyClient.Game.Objects;

namespace AlloyClient.Game;

/// <summary>
/// What the camera follows. That's our own player, unless the server says that we're spectating or controlling something else
/// </summary>
public static class CameraTarget {

    private static int _objectId; // 0 for our own player
    private static bool _isControlled;
    private static Entity _entity;

    /// <summary> Our own player when there's nothing else to look at, only null while there isn't any </summary>
    public static Entity Entity => _entity ?? Map.LocalPlayer;

    /// <summary> Moves along with our player, which isn't shown. Null if we aren't controlling anything </summary>
    public static Entity Controlled => _isControlled && Entity != Map.LocalPlayer ? Entity : null;

    /// <summary> Our player while we control something, that's shown in its place </summary>
    public static bool IsReplaced(Entity entity) => entity == Map.LocalPlayer && Controlled != null;

    /// <summary> Our player can't move meanwhile </summary>
    public static bool IsSpectating => _objectId != 0 && !_isControlled;

    /// <param name="objectId"> It doesn't have to be in the map yet, the camera goes there once it is </param>
    public static void Set(int objectId, bool isControlled) {
        _objectId = objectId == Map.LocalPlayerId ? 0 : objectId;
        _isControlled = isControlled;
    }

    public static void Reset() {
        _objectId = 0;
        _isControlled = false;
        _entity = null;
    }

    /// <summary> To be called every frame after our player moves, but before the camera does. Otherwise it would always be a frame behind </summary>
    public static void Update(double time, double dt) {
        var entity = Map.Entities.GetValueOrDefault(_objectId) ?? Map.LocalPlayer;
        if (entity != Entity) {
            Entity.CameraOffset = Vector2.Zero;
        }

        var last = _entity;
        _entity = entity;
        if (last != null && last != entity && Map.Entities.ContainsKey(last.ObjectId)) {
            last.MoveTo(last.X, last.Y); // walls don't take a tile while we control them
        }

        if (entity != Map.LocalPlayer) { // already did
            entity.Update(time, dt);
        }
    }
}
