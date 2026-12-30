using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Options.Components;
using AlloyClient.Ui.Options.OptionTypes;

namespace AlloyClient.Ui.Options;

public static class OptionTabs {

    private const int CursorSize = 32;

    public static readonly (string Name, Func<Option[][]> Create)[] All = [
        ("Controls", CreateControls),
        ("Hot Keys", CreateHotKeys),
        ("Mouse", CreateMouse),
        ("Chat", CreateChat),
        ("Graphics", CreateGraphics),
        ("Sound", CreateSound),
        ("Extra", CreateExtra)
    ];

    private static Option[][] CreateControls() => [
        [
            new KeyOption(Settings.MoveUp, "Move Up", "This key will move your character up"),
            new KeyOption(Settings.MoveLeft, "Move Left", "This key will move your character to the left")
        ], [
            new KeyOption(Settings.MoveDown, "Move Down", "This key will move your character down"),
            new KeyOption(Settings.MoveRight, "Move Right", "This key will move your character to the right")
        ], [
            Toggle(Settings.AllowRotation, "Allow Camera Rotation", "This toggles whether the camera can be rotated")
        ], [
            new KeyOption(Settings.RotateLeft, "Rotate Left", "This key will rotate the camera to the left", () => Settings.AllowRotation),
            new KeyOption(Settings.RotateRight, "Rotate Right", "This key will rotate the camera to the right", () => Settings.AllowRotation)
        ], [
            new KeyOption(Settings.PrimaryWeapon, "Use Primary Weapon", "This key will fire your weapon, the left mouse button does this by default"),
            new KeyOption(Settings.Special, "Use Special Ability", "This key will activate your special ability")
        ], [
            new KeyOption(Settings.AutoFire, "Autofire Toggle", "This key will toggle autofire"),
            new KeyOption(Settings.ResetCameraAngle, "Reset To Default Camera Angle", "This key will reset the camera angle to the default position")
        ], [
            new KeyOption(Settings.PerformanceStats, "Toggle Performance Stats", "This key will toggle a display of fps and memory usage"),
            new KeyOption(Settings.CenterPlayerKey, "Toggle Centering of Player", "This key will toggle the position between centered and offset")
        ], [
            new KeyOption(Settings.Interact, "Interact/Buy", "This key will allow you to enter a portal or buy an item"),
            new KeyOption(Settings.ToggleBars, "Toggle HP Bars", "This key will show or hide the bars below players and enemies")
        ], [
            new KeyOption(Settings.MinimapZoomIn, "Minimap Zoom In", "This key will zoom in the minimap"),
            new KeyOption(Settings.MinimapZoomOut, "Minimap Zoom Out", "This key will zoom out the minimap")
        ]
    ];

    private static Option[][] CreateHotKeys() => [
        [
            new KeyOption(Settings.HealthPotion, "Use Health Potion", "This key will use health potions if available"),
            new KeyOption(Settings.MagicPotion, "Use Magic Potion", "This key will use magic potions if available")
        ],
        [InventorySlot(Settings.InvOne, 1), InventorySlot(Settings.InvTwo, 2)],
        [InventorySlot(Settings.InvThree, 3), InventorySlot(Settings.InvFour, 4)],
        [InventorySlot(Settings.InvFive, 5), InventorySlot(Settings.InvSix, 6)],
        [InventorySlot(Settings.InvSeven, 7), InventorySlot(Settings.InvEight, 8)],
        [
            new KeyOption(Settings.Escape, "Escape To Nexus", "This key will instantly escape you to the Nexus"),
            new KeyOption(Settings.Options, "Show Options", "This key will bring up the options screen. It can't be changed.", () => false) // without it there'd be no way back in here
        ], [
            new KeyOption(Settings.SwitchTabs, "Switch Tabs", "This key will switch between the available tabs"),
            Toggle(Settings.InventorySwap, "Switch Item To/From Backpack", "Hold the Ctrl key and click on an item to swap it between your inventory and your backpack")
        ], [
            new KeyOption(Settings.ResetMScale, "Reset Map Scale", "This key will reset your map scale to the default"),
            new KeyOption(Settings.SetBagPriority, "Bag Priority", "This key will toggle whether bags are easier to interact with")
        ], [
            new KeyOption(Settings.FullscreenKey, "Fullscreen", "This key will toggle fullscreen mode"),
            new KeyOption(Settings.CharacterStats, "Show Character Stats", "This key will bring up everything that your character has done")
        ],
        ..OnlyIf(AccountData.HasCreativeRank,
            new KeyOption(Settings.ItemMenu, "Item Menu", "This key will bring up a list of every item to choose from")
        ),
        ..OnlyIf(AccountData.HasAdminRank,
            new KeyOption(Settings.GraphicsTest, "Debug: Graphics Test", "This key will bring up the graphics test")
        )
    ];

    private static KeyOption[] CreateKeys() {
        Option[][] keyTabs = [..CreateControls(), ..CreateHotKeys(), ..CreateChat()];
        return keyTabs.SelectMany(row => row).OfType<KeyOption>().ToArray();
    }

    private static Option[][] CreateMouse() {
        var keys = CreateKeys();
        return [
            [MouseButton(Settings.MouseLeft, "Left Button")],
            [MouseButton(Settings.MouseRight, "Right Button")],
            [MouseButton(Settings.MouseMiddle, "Middle Button")],
            [MouseButton(Settings.Mouse4, "Button 4")],
            [MouseButton(Settings.Mouse5, "Button 5")]
        ];

        ButtonOption MouseButton(ButtonSetting setting, string label) => new(setting, keys, label, "Choose which key this button works like");
    }

    private static Option[][] CreateChat() => [
        [
            new KeyOption(Settings.Chat, "Activate Chat", "This key will bring up the chat input box"),
            new KeyOption(Settings.ChatCommand, "Start Chat Command", "This key will bring up the chat with a '/' prepended to allow for commands such as /who, /ignore, etc.")
        ], [
            new KeyOption(Settings.TellKey, "Begin Tell", "This key will bring up a tell (private message) in the chat input box")
        ], [
            new KeyOption(Settings.GuildChat, "Begin Guild Chat", "This key will bring up a guild chat in the chat input box"),
            new KeyOption(Settings.PartyChat, "Begin Party Chat", "This key will bring up a party chat in the chat input box")
        ], [
            Toggle(Settings.ChatVisible, "Show Chat", "This toggles whether the chat is visible"),
            new ChoiceOption<float>(Settings.ChatScale, [1f, 0.9f, 0.8f, 0.7f, 0.6f, 0.5f], Percent, "Chat Scale", "Changes the size of the chat")
        ], [
            new KeyOption(Settings.ChatHistoryUp, "Scroll Chat Up", "This key will scroll up to older messages in the chat"),
            new KeyOption(Settings.ChatHistoryDown, "Scroll Chat Down", "This key will scroll down to newer messages in the chat")
        ], [
            new ChoiceOption<ChatFilter>(Settings.ChatHideList, Enum.GetValues<ChatFilter>(), value => $"{value}", "Show Player Messages", "Choose which players' messages should be shown to you. This includes whispers and global chat."),
            new ChoiceOption<int>(Settings.ChatMinStars, [0, 1, 2, 3, 5, 10], value => $"{value}", "Star Requirement", "Only shows messages from players who have at least this many stars. Guild and party chat are always shown.")
        ], [
            Toggle(Settings.TextBubbles, "Draw Text Bubbles", "This toggles whether messages are also shown in a bubble above whoever said them")
        ]
    ];

    private static Option[][] CreateGraphics() => [
        [
            new ChoiceOption<float>(Settings.DefaultCameraAngle, [7 * MathF.PI / 4, 0f], value => value == 0f ? "0°" : "45°", "Default Camera Angle", "This toggles the default camera angle", () => Settings.CameraAngle.Set(Settings.DefaultCameraAngle)),
            Toggle(Settings.CenterPlayer, "Center On Player", "This toggles whether the player is centered or offset")
        ], [
            new ChoiceOption<FullscreenType>(Settings.FullscreenMode, Enum.GetValues<FullscreenType>(), value => $"{value}", "Fullscreen Type", "Changes which type fullscreen uses", ApplyFullscreenType)
        ], [
            Toggle(Settings.VSync, "VSync", "This toggles whether the frame rate follows your monitor", ApplyFrameRate),
            new ChoiceOption<int>(Settings.FpsCap, [30, 60, 90, 120, 144, 165, 240, 300, 360, -1], value => value > 0 ? $"{value}" : "None", "FPS Cap", "This allows you to choose a frame rate cap", ApplyFrameRate, () => !Settings.VSync)
        ], [
            new ChoiceOption<float>(Settings.CameraZoom, [2f, 1.5f, 1f, 0.9f, 0.8f, 0.7f, 0.6f, 0.5f], Percent, "Zoom", "Zooms your game in and out so you can see more or less at once. You can also use Shift + Scroll."),
            new ChoiceOption<int>(Settings.Cursor, [-1, ..Enumerable.Range(0, CustomCursor.Count)], value => value < 0 ? "OS" : $"{value}", "Cursor", "Changing this will give you a new mouse cursor", Main.OnCursorChange.Dispatch, null, CursorIcon, CursorSize)
        ], [
            Toggle(Settings.Shadows, "Draw Shadows", "This toggles whether shadows are drawn"),
            new ChoiceOption<BarFilter>(Settings.ShownBars, Enum.GetValues<BarFilter>(), GetBarFilterName, "HP Bars", "Choose who has their HP and MP shown in bars below them")
        ]
    ];

    private static Sprite CursorIcon(int index) => index < 0 ? null : new ObjectRect(new ObjectRectConfig {
        Texture = CustomCursor.GetTexture(index), Width = CursorSize, Height = CursorSize, OutlineEnabled = false, GlowEnabled = false
    });

    private static Option[][] CreateSound() => [
        [
            new AudioDeviceOption(Settings.AudioDevice, "Audio Device", "This allows you to choose where sound is played")
        ], [
            Toggle(Settings.PlayMaster, "Play Master", "This toggles whether all sound is played", ApplyMasterVolume),
            new SliderOption(Settings.MasterVolume, 0f, 1f, Percent, "Master Volume", "Changes how loud everything is", ApplyMasterVolume)
        ], [
            Toggle(Settings.PlayMusic, "Play Music", "This toggles whether music is played", ApplyMusicVolume),
            new SliderOption(Settings.MusicVolume, 0f, 1f, Percent, "Music Volume", "Changes how loud the music is", ApplyMusicVolume)
        ], [
            Toggle(Settings.PlaySfx, "Play Sound Effects", "This toggles whether sound effects are played", ApplySfxVolume),
            new SliderOption(Settings.SfxVolume, 0f, 1f, Percent, "Effects Volume", "Changes how loud sound effects are", ApplySfxVolume)
        ], [
            Toggle(Settings.PlayWeaponSounds, "Play Weapon Sounds", "This toggles whether weapon sounds are played", ApplyWeaponVolume),
            new SliderOption(Settings.WeaponVolume, 0f, 1f, Percent, "Weapon Volume", "Changes how loud your weapon is", ApplyWeaponVolume)
        ]
    ];

    private static Option[][] CreateExtra() => [
        [
            Toggle(Settings.DynamicLighting, "Dynamic Lighting", "This toggles whether the light on walls and objects turns with the camera. When off, it always comes from the same side of the map."),
            Toggle(Settings.ReducedParticles, "Reduce Particles", "This toggles whether abilities and other effects show fewer particles")
        ], [
            Toggle(Settings.AllyShots, "Show Ally Shots", "This toggles whether shots from other players are shown", OptionsChanged.Send),
            Toggle(Settings.AllyDamage, "Show Ally Damage", "This toggles whether damage dealt and taken by other players is shown", OptionsChanged.Send)
        ], [
            Toggle(Settings.AllyParticles, "Show Ally Particles", "This toggles whether effects of other players' abilities are shown", OptionsChanged.Send),
            Toggle(Settings.AllyNotifications, "Show Ally Notifications", "This toggles whether text above other players is shown, like when they get healed", OptionsChanged.Send)
        ], [
            Toggle(Settings.AllyEntities, "Show Ally Summons", "This toggles whether what other players summon is shown, like decoys and pets", OptionsChanged.Send),
            Toggle(Settings.AmbientOcclusion, "Ambient Occlusion", "This toggles whether the ground gets darker next to walls")
        ], [
            Toggle(Settings.TradePopup, "Show Trade Requests", "This toggles whether a panel is shown when someone wants to trade with you. They're always in the chat."),
            Toggle(Settings.GuildInvitePopup, "Show Guild Invites", "This toggles whether a panel is shown when someone invites you to a guild. They're always in the chat.")
        ], [
            Toggle(Settings.ShowFameGain, "Show Fame Gain", "This toggles whether text is shown above you when you get fame"),
            Toggle(Settings.ShowXpAtMaxLevel, "Always Show XP", "This toggles whether the XP you get is still shown above you at level 20")
        ], [
            Toggle(Settings.HurtFlash, "Low HP Flash", "This toggles whether the edges of the screen turn red when you're about to die"),
            Toggle(Settings.PlayerArrows, "Show Player Arrows", "This toggles whether arrows at the edge of the screen point at nearby players and the ones you have locked")
        ], [
            Toggle(Settings.ShowProTips, "Show Pro Tips", "This toggles whether a tip is shown when you enter a dungeon or realm")
        ],
        ..OnlyIf(AccountData.HasAdminRank,
            Toggle(Settings.ShowEntityNames, "Debug: Entity Names", "This toggles whether every entity's name is shown below its sprite"),
            Toggle(Settings.DisableHitChecks, "Debug: No Hit Checks", "This toggles whether your client stops checking what shots hit. Yours won't damage enemies, but the server can still damage you")
        )
    ];

    /// <summary> A row that accounts without the rank don't see. Whatever it changes has to check the rank too, the settings are kept when switching accounts </summary>
    private static Option[][] OnlyIf(bool hasRank, params Option[] row) => hasRank ? [row] : [];

    private static ChoiceOption<bool> Toggle(ValueSetting<bool> setting, string label, string description, Action onChange = null) => new(setting, [true, false], value => value ? "On" : "Off", label, description, onChange);

    private static KeyOption InventorySlot(InputSetting setting, int slot) => new(setting, $"Use Inventory Slot {slot}", $"Use item in inventory slot {slot}");

    private static string GetBarFilterName(BarFilter filter) => filter switch {
        BarFilter.None => "Off",
        BarFilter.SelfAndEnemies => "Self & En.",
        _ => $"{filter}"
    };

    private static string Percent(float value) => $"{value * 100:0}%";

    private static void ApplyMasterVolume() => Audio.SetMasterVolume(Settings.GetMasterVolume());

    private static void ApplyMusicVolume() => Audio.MusicChannel.SetVolume(Settings.GetMusicVolume());

    private static void ApplySfxVolume() => Audio.SfxChannel.SetVolume(Settings.GetSfxVolume());

    private static void ApplyWeaponVolume() => Audio.WeaponChannel.SetVolume(Settings.GetWeaponVolume());

    private static void ApplyFrameRate() => Main.OnScreenChange.Dispatch(ScreenManager.IsInGame ? ScreenType.Game : ScreenType.Menu);

    private static void ApplyFullscreenType() {
        if (Settings.FullscreenState) {
            Main.OnFullscreenToggle.Dispatch();
        }
    }
}
