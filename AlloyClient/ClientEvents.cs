namespace AlloyClient;

/// <summary>
/// For <see cref="AlloyTrace"/>, needs <c>--providers AlloyClient.ClientEvents</c>
/// </summary>
public enum ClientEvents {

    // Update, every frame
    Player, // ours, and what the camera follows
    Hud, // also input, chat and everything else over the map
    Entities,
    Minimap, // inside of UiLib's EnterFrame

    // Update, only when there's something to do
    ReceivePackets, // what they do, not the reading
    SendPackets,
    OwnShots, // hit checks, 60 times per second
    EnemyShots, // same, inside of Player
    MoveShots,
    Effects, // the ones that aren't part of an entity

    // Draw, every frame
    FindVisible, // which entities the next ones have to go through
    Tiles,
    GroundObjects,
    Shadows,
    Models, // also connected walls
    Walls,
    Sprites, // only collects them, the next two do the rest. Animated walls are part of it
    SortSprites,
    FlushSprites, // upload and draw calls

    // Draw, only when there's something to do
    Particles,
    UploadTiles, // once for each chunk, inside of Tiles
    UploadConnected, // inside of Models
    UploadWalls, // once for each chunk, inside of Walls
    UploadMinimap, // once for each chunk
    ScreenEffects
}
