# Missing features

Features the AS3 clients (Astrum and Raccoon) have and this client doesn't yet. Remove an entry, or the part of it that's done, once it's ported.

AS3 paths are inside `com/company/assembleegameclient/`, unless they start with `kabam/` or `client/`.

## Map editor

- **In:** both, the behavior editor only in Astrum.
- **Missing:** everything. Drawing, erasing, sampling and editing tiles, choosers for ground/objects/regions, undo/redo, loading and saving maps, and testing a map on the server. Astrum adds an editor for enemy behaviors with a preview.
- **Already here:** an "editor" button on the title screen that does nothing, and an always empty `MapJSON` in `Hello` (used for testing maps).
- **AS3 files:** `mapeditor/`, `editor/`, `kabam/rotmg/ui/view/NewEditorScreen.as`, `BehaviorMakerScreen.as` (Astrum)
- **Files:** `AlloyClient/Ui/Screens/TitleScreen.cs`, `AlloyClient/Networking/Packets/Outgoing/Hello.cs`

## Trading

- **In:** both.
- **Missing:** the trade window (both inventories, picking items, accept/cancel), the panel for an incoming request, and "Trade" in the player menu.
- **Already here:** all the packets, but the incoming ones have empty handlers and the outgoing ones are never sent.
- **AS3 files:** `ui/TradePanel.as`, `ui/TradeInventory.as`, `ui/panels/TradeRequestPanel.as`
- **Files:** `AlloyClient/Networking/Packets/Incoming/Trade*.cs`, `Outgoing/*Trade.cs`

## Guilds

- **In:** both.
- **Missing:** creating and leaving a guild, inviting players and answering an invite, the guild board (read and edit), the guild chronicle (member list, change ranks, kick), and the color for guild members on the minimap and in the player list.
- **Already here:** the guild hall portal, the guild merchant, guild chat, `GuildRank`, and all the packets (handlers empty, never sent). The guild color is there too, but nothing sets `Player.IsFellowGuild`.
- **AS3 files:** `ui/guild/`, `ui/board/`, `ui/panels/GuildInvitePanel.as`, `account/ui/CreateGuildFrame.as`
- **Files:** `AlloyClient/Game/Components/Hud/InteractPanel.cs`, `AlloyClient/Game/Objects/Player.cs`

## Nearby players and parties

- **In:** both, parties only in Astrum.
- **Missing:** the list of nearby players in the HUD (locked players first), its tooltip (HP/MP, guild, equipment), and the full player menu (teleport, invite to guild, lock, ignore, trade, and in Astrum whisper and invite to party). Astrum's parties are missing completely.
- **Already here:** an empty `PartyPanel`, lock/ignore methods and packets in `PartyData` that no UI uses, and the minimap menu with teleport. `Player.PartyId` is there but nothing reads it.
- **AS3 files:** `ui/panels/PartyPanel.as`, `ui/menu/PlayerMenu.as`, `ui/tooltip/PlayerToolTip.as`, `objects/Party.as`
- **Files:** `AlloyClient/Game/Components/Hud/Panels/PartyPanel.cs`, `AlloyClient/Game/PartyData.cs`, `AlloyClient/Ui/Components/Menus/PlayerGroupMenu.cs`

## Quests and arrows

- **In:** both.
- **Missing:** the current quest enemy, the arrow pointing to it with its tooltips, the "Quest Complete!" text, and the arrows at the screen edge for players that are out of view.
- **Already here:** the `QuestObjId` packet, with an empty handler.
- **AS3 files:** `map/Quest.as`, `map/partyoverlay/`, `ui/tooltip/QuestToolTip.as`, `PortraitToolTip.as`
- **Files:** `AlloyClient/Networking/Packets/Incoming/QuestObjId.cs`

## Abilities

- **In:** both.
- **Missing:** using the ability item, with the MP and cooldown checks, shooting its projectiles, and dimming the slot when silenced. Astrum adds abilities that are held and released, a cooldown on the slot, bars for sheath and quiver, and a guide while hovering the slot.
- **Already here:** the ability key is read, but does nothing.
- **AS3 files:** `objects/Player.as` (`useAltWeapon`), `map/mapoverlay/AbilityGuideOverlay.as` (Astrum)
- **Files:** `AlloyClient/Game/Components/UserInput.cs`, `AlloyClient/Game/Components/Hud/Inventory/EquippedGrid.cs`

## Using items

- **In:** both.
- **Missing:** using items with the number keys, the health and magic potion keys, double click to equip/use/take, ctrl click to move between inventory and backpack, dropping an item on the inventory's background or the potion slots, putting dropped items into the open bag, and the key to switch tabs.
- **Already here:** dragging to swap or drop, shift click to use, the backpack tab and the potion slots. The keys are read, but do nothing. Buying potions is left out on purpose.
- **AS3 files:** `ui/panels/itemgrids/ItemGrid.as`, `itemtiles/InteractiveItemTile.as`, `game/MapUserInput.as`
- **Files:** `AlloyClient/Game/Components/Hud/Inventory/ItemTile.cs`, `AlloyClient/Game/Components/UserInput.cs`

## Combat

- **In:** both.
- **Missing:**
  - Damage: defense, armor piercing and the server's random numbers aren't used, so the damage text is only a guess. The `Damage` packet is ignored.
  - Shots from other players and allies, and shots the server fires for the player.
  - Area damage from enemies (`Aoe`, also needs `AoeAck`).
  - Damage from the ground, and tiles that push the player.
  - Condition effects in the hit text ("Slowed", "Immune", ...).
  - Astrum only: more projectile paths (`CirclePath2`, `CirclePath3`, `LinePath2`, `OrbitPath`) and removing an enemy's shots when the server says so.
- **Already here:** the player's and enemies' own shots with hit detection, and the packets with empty handlers.
- **AS3 files:** `objects/Projectile.as`, `objects/GameObject.as` (`damage`), `kabam/rotmg/messaging/impl/GameServerConnection.as`
- **Files:** `AlloyClient/Game/Objects/Projectile.cs`, `Player.cs`, `AlloyClient/Networking/Packets/Incoming/Damage.cs`, `AllyShoot.cs`, `ServerPlayerShoot.cs`, `Aoe.cs`

## Condition effects

- **In:** both, the timers only in Astrum.
- **Missing:**
  - Movement: slowed, speedy, confused, paralyzed and stasis don't change anything.
  - Looks: invisible, stasis, paused, hallucinating, hexed, drunk (blurry screen), blind (gray screen) and darkness.
  - Icons for unstable, silenced, petrify, curse, darkness and exposed. The boosts and debuffs after them aren't in the table at all, and the `Condition2` stat isn't read.
  - Astrum only: a list of the active effects with the time left.
- **Already here:** stunned, dazed and berserk change shooting, and most effects of the first batch have icons.
- **AS3 files:** `util/ConditionEffect.as`, `objects/GameObject.as`, `objects/Player.as`, `ui/effects/ActiveEffectsDisplay.as` (Astrum)
- **Files:** `AlloyClient/Game/ConditionEffect.cs`, `AlloyClient/Game/Objects/Player.cs`, `Entity.cs`

## Particles and world effects

- **In:** both.
- **Missing:** everything sent with `ShowEffect` (heal, teleport, throw, nova, poison, lightning, traps, earthquake, flashing, ...), effects from the XMLs other than the fountain (gas, vents, bubbles, custom particles), particles when a shot hits a wall, blood colors, and the death and level up effects.
- **Already here:** fountain, hit, ring, spark and sparker effects, and the `EffectType` enum.
- **AS3 files:** `objects/particles/`, `kabam/rotmg/messaging/impl/GameServerConnection.as` (`onShowEffect`)
- **Files:** `AlloyClient/ParticleEffects/`, `AlloyClient/Networking/Packets/Incoming/ShowEffect.cs`

## Floating text and notifications

- **In:** both.
- **Missing:** the text above objects sent by the server (`Notification`), "+XP", "+Fame", "Level Up!", healing, and `GlobalNotification`. Raccoon shows texts one after another so they don't overlap.
- **Already here:** `NotificationLayer` and `CharacterStatusText`, used for damage only.
- **AS3 files:** `map/mapoverlay/`, `objects/Player.as`
- **Files:** `AlloyClient/Networking/Packets/Incoming/Notification.cs`, `GlobalNotification.cs`, `AlloyClient/Ui/Character/NotificationLayer.cs`

## Sound effects and music

- **In:** both.
- **Missing:**
  - Sound effects: button clicks, errors, moving items, potions, no mana, loot, level up, weapon shots, monster hits and deaths (set in the XMLs), and the `PlaySound` packet.
  - Music: only one song plays everywhere. Astrum gets a song per map from the server (`MapInfo`) and has one for the death screen.
- **Already here:** the audio engine with volumes, fades and device selection. The death screen has a sound.
- **AS3 files:** `sound/`, `objects/ObjectProperties.as`
- **Files:** `AlloyClient/Main.cs`, `AlloyClient/Networking/Packets/Incoming/PlaySound.cs`

## Object looks

- **In:** both.
- **Missing:**
  - Timed animations (`<Animation>`). About 800 objects in the XMLs have one and only show their first texture.
  - Names above anything that isn't a player, like portals and gravestones (`ShowName`), and the star and guild color in player names.
  - 3D models: `Four High Wall` (over 200 objects), `ThreeSideCube`, `Light Shaft`, `Light Shaft Quad`, `Oryx Door`, `Oryx Cage`, `Oryx Hung Cage`, `Column One and a Half` and `Pet Upgrader Obj`. `Ico`, `Octa`, `Dodec` and `Tetra` have a file, but under their long names, so they aren't found.
  - XML options: `DrawUnder`, `ShadowColor`, `DontFaceAttacks` and `BloodColor`.
  - Merchants popping in when their item changes, spider webs turning toward walls, and random textures picked by object id (so everyone sees the same one).
  - Astrum only: a flash when enemies take damage, and a glow for legendary players.
- **Already here:** alternate textures are loaded but not shown yet, see also `bugs.md`.
- **AS3 files:** `objects/GameObject.as`, `objects/animation/`, `engine3d/Model3D.as`, `objects/SpiderWeb.as`
- **Files:** `AlloyClient/Game/Objects/Entity.cs`, `ModelObject.cs`, `AlloyClient/Assets/AssetParser.cs`, `ModelData.cs`

## Map backgrounds and screen overlays

- **In:** both, the map loading screen only in Raccoon.
- **Missing:** the star and nexus backgrounds behind maps, the breath bar with the red screen when drowning, the player flashing red at low HP, and Raccoon's loading screen with the map's name and difficulty.
- **Already here:** `Map.Background` and `Player.OxygenBar` are read, but nothing uses them.
- **AS3 files:** `background/`, `map/`, `kabam/rotmg/maploading/` (Raccoon)
- **Files:** `AlloyClient/Game/Map.cs`, `AlloyClient/Game/Objects/Player.cs`

## HUD displays

- **In:** both, except where noted.
- **Missing:** the player's stars and guild at the top left, gold and fame in the Nexus and vault, and the buttons for Nexus and options. Astrum adds the map's name and difficulty and an icon for being in combat. Raccoon adds a display for dungeon keys.
- **AS3 files:** `game/GameSprite.as`, `kabam/rotmg/ui/view/`
- **Files:** `AlloyClient/Game/GameScreen.cs`, `AlloyClient/Game/Components/Hud/HudView.cs`

## Panels of interactive objects

- **In:** both, except where noted.
- **Missing:** "Change Characters" (`CharacterChanger`), the empty gift chest (`ClosedGiftChest`), signs (`Sign`), and in Raccoon choosing a name (`NameChanger`) and buying gold (`MoneyChanger`). The panels for guilds are listed under Guilds.
- **Already here:** portals, containers, merchants, vault chests and the wardrobe.
- **AS3 files:** `objects/`, `ui/panels/`
- **Files:** `AlloyClient/Game/Components/Hud/InteractPanel.cs`

## Tooltips

- **In:** both.
- **Missing:** most of the item tooltip: damage, shots, range, rate of fire, MP cost, effects, doses, who can use it, soulbound, how to use it, and comparing it with the equipped item. The tooltips for ranks (stars) and classes are missing too.
- **Already here:** icon, name, tier, description, stat boosts and fame bonus. 46 items show "Invalid Stat!", and some descriptions show a literal `\n`.
- **AS3 files:** `ui/tooltip/`
- **Files:** `AlloyClient/Ui/Components/Tooltips/EquipmentToolTip.cs`

## Options

- **In:** both, except where noted.
- **Missing:**
  - Options that are in the menu but do nothing: performance stats, center player (and its key), switch tabs, backpack swap, reset map scale, bag priority, tell list, show chat, chat scale, particles and render distance. The item, potion and ability keys are listed under Using items and Abilities.
  - Options that aren't there: minimap zoom keys, quest portraits, shadows, text bubbles, trade and guild invite popups, health bars, custom cursors, weapon sounds, and hiding shots, damage and notifications of allies.
  - Astrum only: keys for the special ability, crouching, showing all stats and teleporting to places, lists for which players and allies to show, damage counter, tier tags, projectile outlines and quality.
  - Astrum also has the options on the title screen.
- **AS3 files:** `ui/options/`, `parameters/Parameters.as`
- **Files:** `AlloyClient/Game/Components/Options/OptionTabs.cs`, `AlloyClient/Settings.cs`

## Chat

- **In:** both, except where noted.
- **Missing:** the tell key filling in the last person who wrote (AS3 goes through all of them), the server's time for speech bubbles, the `/mscale` command, and in Astrum the colors for party chat.
- **Already here:** `ChatBox` has a field for the last person, but nothing sets it.
- **AS3 files:** `ui/TextBox.as`, `map/mapoverlay/SpeechBalloon.as`
- **Files:** `AlloyClient/Game/Components/Hud/Chat/ChatBox.cs`, `ChatBoxLine.cs`

## Menu screens and account

- **In:** both, except where noted.
- **Missing:** the player's stars and guild at the top left of the menu screens. Raccoon adds resetting a forgotten password, buying gold, the credits screen, a warning and disconnect after being idle for 20 minutes.
- **Already here:** login, register, change password, characters, classes, skins, servers, legends and graveyard.
- **AS3 files:** `screens/AccountScreen.as`, `account/ui/`, `game/IdleWatcher.as`, `ui/PicView.as` (Raccoon)
- **Files:** `AlloyClient/Ui/Screens/ScreenBase.cs`
