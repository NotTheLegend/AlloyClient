using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui.Options.Components;
using AlloyClient.Ui.Options.OptionTypes;

namespace AlloyClient.Ui.Options;

public static class OptionTabs {

    private const int CursorSize = 32;

    private static readonly ControllerButton[] ControllerButtons = [
        ControllerButton.South, ControllerButton.East, ControllerButton.West, ControllerButton.North,
        ControllerButton.Select, ControllerButton.LeftShoulder, ControllerButton.RightShoulder, ControllerButton.LeftTrigger, ControllerButton.RightTrigger, ControllerButton.LeftStick, ControllerButton.RightStick,
        ControllerButton.DPadUp, ControllerButton.DPadDown, ControllerButton.DPadLeft, ControllerButton.DPadRight,
        ControllerButton.Touchpad, ControllerButton.Share, ControllerButton.LeftPaddle1, ControllerButton.LeftPaddle2, ControllerButton.RightPaddle1, ControllerButton.RightPaddle2
    ];

    public static readonly ControllerButton[] QuickActionButtons = [ControllerButton.West, ControllerButton.South, ControllerButton.East, ControllerButton.North];

    public static readonly (string Name, Func<Option[][]> Create)[] All = [
        ("Controls", CreateControls),
        ("Hot Keys", CreateHotKeys),
        ("Mouse", CreateMouse),
        ("Controller", CreateController),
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
            new KeyOption(Settings.Interact, "Interact/Buy", "This key will allow you to enter a portal or buy an item")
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
            new KeyOption(Settings.FullscreenKey, "Fullscreen", "This key will toggle fullscreen mode")
        ]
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

    // Has the names and buttons of the connected controller, all of them if there's none
    private static Option[][] CreateController() {
        var controller = DisplayManager.Controller;
        var keys = CreateKeys();
        KeyOption[] buttonKeys = [
            new KeyOption(Settings.QuickActions, "Quick Actions", ""),
            new KeyOption(Settings.HudFocus, "HUD Focus", ""),
            new KeyOption(Settings.FreeCursor, "Free Cursor", ""),
            ..keys
        ];
        var buttons = ControllerButtons.Where(button => !controller.IsConnected || controller.HasButton(button));
        return [
            [new FixedOption("Move", "Left Stick", "The left stick always moves your character")],
            [new FixedOption("Aim", "Right Stick", "The right stick moves the cursor, around your character while you're playing. With HUD Focus it moves through your items instead.")],
            [new FixedOption("Show Options", GetName(ControllerButton.Start), "This button always brings up the options screen")],
            ..buttons.Select(button => new Option[] { new ButtonOption(Settings.GetSetting(button), buttonKeys, GetName(button), "Choose which key this button works like") }),
            ..QuickActionButtons.Select(button => new Option[] { new ButtonOption(Settings.GetQuickAction(button), keys, $"Quick Action {GetName(button)}", "Choose what this button does while you hold the one for Quick Actions") })
        ];

        string GetName(ControllerButton button) => ControllerNames.Get(button, controller.Type);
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
            new ChoiceOption<ChatFilter>(Settings.ChatHideList, Enum.GetValues<ChatFilter>(), value => $"{value}", "Show Player Messages", "Choose which players' messages should be shown to you. This includes whispers and global chat.")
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
        ]
    ];

    private static Option[][] CreateExtra() => [
        [
            Toggle(Settings.DynamicLighting, "Dynamic Lighting", "This toggles whether the light on walls and objects turns with the camera. When off, it always comes from the same side of the map."),
            Toggle(Settings.ReducedParticles, "Reduce Particles", "This toggles whether abilities and other effects show fewer particles")
        ], [
            Toggle(Settings.AllyShots, "Show Ally Shots", "This toggles whether shots from other players' abilities are shown", OptionsChanged.Send),
            Toggle(Settings.AllyDamage, "Show Ally Damage", "This toggles whether damage dealt and taken by other players is shown", OptionsChanged.Send)
        ], [
            Toggle(Settings.AllyParticles, "Show Ally Particles", "This toggles whether effects of other players' abilities are shown", OptionsChanged.Send),
            Toggle(Settings.AllyNotifications, "Show Ally Notifications", "This toggles whether text above other players is shown, like when they get healed", OptionsChanged.Send)
        ], [
            Toggle(Settings.AllyEntities, "Show Ally Summons", "This toggles whether what other players summon is shown, like decoys and pets", OptionsChanged.Send)
        ], [
            Toggle(Settings.ShowEntityNames, "Debug: Entity Names", "This toggles whether every entity's name is shown below its sprite"),
            Toggle(Settings.DisableHitChecks, "Debug: No Hit Checks", "This toggles whether your client stops checking what shots hit. Yours won't damage enemies, but the server can still damage you")
        ]
    ];

    private static ChoiceOption<bool> Toggle(ValueSetting<bool> setting, string label, string description, Action onChange = null) => new(setting, [true, false], value => value ? "On" : "Off", label, description, onChange);

    private static KeyOption InventorySlot(InputSetting setting, int slot) => new(setting, $"Use Inventory Slot {slot}", $"Use item in inventory slot {slot}");

    private static string Percent(float value) => $"{value * 100:0}%";

    private static void ApplyMasterVolume() => Audio.SetMasterVolume(Settings.GetMasterVolume());

    private static void ApplyMusicVolume() => Audio.MusicChannel.SetVolume(Settings.GetMusicVolume());

    private static void ApplySfxVolume() => Audio.SfxChannel.SetVolume(Settings.GetSfxVolume());

    private static void ApplyFrameRate() => Main.OnScreenChange.Dispatch(ScreenManager.IsInGame ? ScreenType.Game : ScreenType.Menu);

    private static void ApplyFullscreenType() {
        if (Settings.FullscreenState) {
            Main.OnFullscreenToggle.Dispatch();
        }
    }
}
