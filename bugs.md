# Known bugs

Bugs that are known but not fixed yet. Remove an entry once it's fixed.

## Server updates overwrite each other when two arrive in one frame

- **Found:** 2026-12-24, reproduced for `NewTick` and `Update`.
- **What happens:** if two `NewTick` packets arrive before the next frame, the first one's stats are lost (HP, items, names, ...). The server only sends changes, so the old value stays until it changes again. With `Update`, new objects go missing (of three merchants sent in one frame, only the last one showed up). Removed objects and tiles are stored the same way, so they should have the problem too. Most likely during lag spikes and while loading.
- **Cause:** both packets keep their data in static buffers (`_statsBuffer`, `_tilesBuffer`, `_newObjsBuffer`, `_dropsBuffer`, and `StatsPool` in `ObjectStats`/`ObjectDef`). `Client.ProcessReceive` reads packets as they arrive, but `HandleIncomingPackets` only handles them once per frame, so reading the second packet overwrites the first.
- **Reproduce:** send two `NewTick` packets for the same object right after each other, each with a different stat. Only the second stat is applied.
- **Possible fix:** let each packet object own its buffers. Packets are pooled, so the buffers still get reused.
- **Files:** `AlloyClient/Networking/Packets/Incoming/NewTick.cs`, `Update.cs`, `AlloyClient/Networking/Structs/DataObjects/ObjectStats.cs`, `ObjectDef.cs`

## Glow and alternate textures from the server are ignored

- **Found:** 2026-12-24, by comparing the stat numbers.
- **What happens:** enemies that change their look (`SetAltTexture` on the server) keep their old texture. Glow sent by the server would be ignored too.
- **Cause:** AlloyServer uses 83 for `Glow` and 84 for `AltTextureIndex`, the client expects 127 and 128. In the client, 83 and 84 are unused leftovers from Astrum (`PrimaryConstellation`, `SecondaryConstellation`).
- **Possible fix:** move both to 83 and 84, the same way `PortalUsable` was moved to 85.
- **Files:** `AlloyClient/Networking/Enums/StatsType.cs`
