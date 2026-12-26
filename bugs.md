# Known bugs

Bugs that are known but not fixed yet. Remove an entry once it's fixed.

## Glow and alternate textures from the server are ignored

- **Found:** 2026-12-24, by comparing the stat numbers.
- **What happens:** enemies that change their look (`SetAltTexture` on the server) keep their old texture. Glow sent by the server would be ignored too.
- **Cause:** AlloyServer uses 83 for `Glow` and 84 for `AltTextureIndex`, the client expects 127 and 128. In the client, 83 and 84 are unused leftovers from Astrum (`PrimaryConstellation`, `SecondaryConstellation`).
- **Possible fix:** move both to 83 and 84, the same way `PortalUsable` was moved to 85.
- **Files:** `AlloyClient/Networking/Enums/StatsType.cs`
