using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;
using OpenTK.Platform;

namespace AlloyClient;

public static class Settings {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(Settings));

    private const string LocalFolderName = "AlloyClient";
    private const string AccountFileName = "account.xml";
    private const string SettingsFileName = "settings.xml";

    private static readonly string AccountFilePath;
    private static readonly string SettingsFilePath;

    public const string BuildVersion = "0.3.3";
    public const string BuildLabel = $"Alloy v{BuildVersion}";

    public const string AppEngineAddress = "127.0.0.1";
    public const string AppEnginePort = "8080";
    public const string AppEngineUrl = $"http://{AppEngineAddress}:{AppEnginePort}";

    public const int AppEngineTimeout = 10000;

    public const string GameServerAddress = "127.0.0.1";
    public const ushort GameServerPort = 2050;

    public const bool ShowAllSkins = true; // also the ones with NoSkinSelect
    public const bool UnlockAllSkins = false; // for testing: shows all of them as owned, but the server still checks if they are
    public const bool UnlockAllClasses = true; // off = they need levels or gold, the server doesn't check it yet
    public const bool RandomizeDyes = false; // for testing, your player gets new dyes every second

    public const int DefaultScreenWidth = 1280;
    public const int DefaultScreenHeight = 720;

    public const float MinCameraZoom = 0.5f;
    public const float MaxCameraZoom = 5;

    public static Vector2i ScreenSize;
    
    #region HOTKEYS
    
    // Movement
    public static readonly InputSetting MoveUp = new(Scancode.W);
    public static readonly InputSetting MoveDown = new(Scancode.S);
    public static readonly InputSetting MoveLeft = new(Scancode.A);
    public static readonly InputSetting MoveRight = new(Scancode.D);

    // Camera
    public static readonly InputSetting RotateLeft = new(Scancode.Q);
    public static readonly InputSetting RotateRight = new(Scancode.E);
    public static readonly InputSetting ResetCameraAngle = new(Scancode.Z);
    public static readonly InputSetting CenterPlayerKey = new(Scancode.X);

    // Key
    public static readonly InputSetting Options = new(Scancode.Escape);
    public static readonly InputSetting AutoFire = new(Scancode.I);
    public static readonly InputSetting PrimaryWeapon = new(Scancode.Unknown);
    public static readonly InputSetting Special = new(Scancode.Spacebar);
    public static readonly InputSetting Interact = new(Scancode.D0);
    public static readonly InputSetting Escape = new(Scancode.R);

    // Chat
    public static readonly InputSetting Chat = new(Scancode.Return);
    public static readonly InputSetting ChatCommand = new(Scancode.QuestionMark);
    public static readonly InputSetting TellKey = new(Scancode.Tab);
    public static readonly InputSetting GuildChat = new(Scancode.G);
    public static readonly InputSetting PartyChat = new(Scancode.P);
    public static readonly InputSetting ChatHistoryUp = new(Scancode.PageUp);
    public static readonly InputSetting ChatHistoryDown = new(Scancode.PageDown);

    // Inventory
    public static readonly InputSetting HealthPotion = new(Scancode.F);
    public static readonly InputSetting MagicPotion = new(Scancode.V);
    public static readonly InputSetting InvOne = new(Scancode.D1);
    public static readonly InputSetting InvTwo = new(Scancode.D2);
    public static readonly InputSetting InvThree = new(Scancode.D3);
    public static readonly InputSetting InvFour = new(Scancode.D4);
    public static readonly InputSetting InvFive = new(Scancode.D5);
    public static readonly InputSetting InvSix = new(Scancode.D6);
    public static readonly InputSetting InvSeven = new(Scancode.D7);
    public static readonly InputSetting InvEight = new(Scancode.D8);
    
    // Misc
    public static readonly InputSetting PerformanceStats = new(Scancode.F5);
    public static readonly InputSetting SwitchTabs = new(Scancode.B);
    public static readonly InputSetting ResetMScale = new(Scancode.Unknown);
    public static readonly InputSetting SetBagPriority = new(Scancode.Unknown);
    public static readonly InputSetting FullscreenKey = new(Scancode.F11);
    public static readonly InputSetting GraphicsTest = new(Scancode.F8); // debug: Polygon/Graphics test overlay

    // Mouse
    public static readonly ButtonSetting MouseLeft = new(PrimaryWeapon);
    public static readonly ButtonSetting MouseRight = new();
    public static readonly ButtonSetting MouseMiddle = new();
    public static readonly ButtonSetting Mouse4 = new();
    public static readonly ButtonSetting Mouse5 = new();

    // Only for controllers
    public static readonly InputSetting QuickActions = new();
    public static readonly InputSetting HudFocus = new();
    public static readonly InputSetting FreeCursor = new();

    // Controller, the sticks and start can't be changed
    public static readonly ButtonSetting ControllerSouth = new(Interact);
    public static readonly ButtonSetting ControllerEast = new();
    public static readonly ButtonSetting ControllerWest = new(HealthPotion);
    public static readonly ButtonSetting ControllerNorth = new(MagicPotion);
    public static readonly ButtonSetting ControllerSelect = new(Escape);
    public static readonly ButtonSetting ControllerLeftShoulder = new(QuickActions);
    public static readonly ButtonSetting ControllerRightShoulder = new(HudFocus);
    public static readonly ButtonSetting ControllerLeftTrigger = new(Special);
    public static readonly ButtonSetting ControllerRightTrigger = new(PrimaryWeapon);
    public static readonly ButtonSetting ControllerLeftStick = new();
    public static readonly ButtonSetting ControllerRightStick = new(FreeCursor);
    public static readonly ButtonSetting ControllerDPadUp = new(AutoFire);
    public static readonly ButtonSetting ControllerDPadDown = new(SwitchTabs);
    public static readonly ButtonSetting ControllerDPadLeft = new(RotateLeft);
    public static readonly ButtonSetting ControllerDPadRight = new(RotateRight);
    public static readonly ButtonSetting ControllerTouchpad = new(Escape);
    public static readonly ButtonSetting ControllerShare = new();
    public static readonly ButtonSetting ControllerLeftPaddle1 = new();
    public static readonly ButtonSetting ControllerLeftPaddle2 = new();
    public static readonly ButtonSetting ControllerRightPaddle1 = new();
    public static readonly ButtonSetting ControllerRightPaddle2 = new();

    // What these do while the quick actions button is held
    public static readonly ButtonSetting QuickWest = new(InvOne);
    public static readonly ButtonSetting QuickSouth = new(InvTwo);
    public static readonly ButtonSetting QuickEast = new(InvThree);
    public static readonly ButtonSetting QuickNorth = new(InvFour);
    
    #endregion
    
    #region VALUES

    // Random
    public static readonly ValueSetting<PacketLogLevel> PacketLogging = new(PacketLogLevel.Off);
    public static readonly ValueSetting<ushort> SelectedGameServerPort = new(GameServerPort);
    public static readonly ValueSetting<int> LastCharacterId = new(-1);
    
    // Camera
    public static readonly ValueSetting<int> MaxRenderDistance = new(20);
    public static readonly ValueSetting<bool> CenterPlayer = new(true);
    public static readonly ValueSetting<float> CameraAngle = new(0f);
    public static readonly ValueSetting<float> DefaultCameraAngle = new(0f);
    public static readonly ValueSetting<float> CameraZoom = new(1f);
    public static readonly ValueSetting<bool> AllowRotation = new(true);
    public static readonly ValueSetting<float> RotateSpeed = new(0.003f);

    // Screen
    public static readonly ValueSetting<int> FpsCap = new(-1);
    public static readonly ValueSetting<int> Cursor = new(4); // index in the cursors sheet, -1 is the normal one
    public static readonly ValueSetting<bool> VSync = new(false);
    public static readonly ValueSetting<WindowMode> LastWindowMode = new(WindowMode.Normal);
    public static readonly ValueSetting<int> LastWindowPositionX = new(0);
    public static readonly ValueSetting<int> LastWindowPositionY = new(0);
    public static readonly ValueSetting<int> LastWindowWidth = new(DefaultScreenWidth);
    public static readonly ValueSetting<int> LastWindowHeight = new(DefaultScreenHeight);
    public static readonly ValueSetting<FullscreenType> FullscreenMode = new(FullscreenType.Borderless);
    public static readonly ValueSetting<bool> FullscreenState = new(false);

    // Audio
    public static readonly ValueSetting<string> AudioDevice = new(""); // empty = the system's default
    public static readonly ValueSetting<float> MasterVolume = new(0.5f);
    public static readonly ValueSetting<float> MusicVolume = new(1f);
    public static readonly ValueSetting<float> SfxVolume = new(1f);
    public static readonly ValueSetting<bool> PlayMaster = new(true);
    public static readonly ValueSetting<bool> PlayMusic = new(true);
    public static readonly ValueSetting<bool> PlaySfx = new(true);
    
    // Chat
    public static readonly ValueSetting<bool> ChatVisible = new(true);
    public static readonly ValueSetting<float> ChatScale = new(1f);
    public static readonly ValueSetting<ChatFilter> ChatHideList = new(ChatFilter.All);

    // Particles
    public static readonly ValueSetting<bool> EyeCandyParticles = new(true);
    public static readonly ValueSetting<bool> ReducedParticles = new(false);

    // Allies, everyone else and what they summon
    public static readonly ValueSetting<bool> AllyDamage = new(true);
    public static readonly ValueSetting<bool> AllyEntities = new(true);
    public static readonly ValueSetting<bool> AllyNotifications = new(true);
    public static readonly ValueSetting<bool> AllyParticles = new(true);
    public static readonly ValueSetting<bool> AllyShots = new(true);

    // Other
    public static readonly ValueSetting<bool> ToggleLeftToMax = new(true);
    public static readonly ValueSetting<bool> ToggleBarText = new(true);
    public static readonly ValueSetting<bool> InventorySwap = new(true);
    public static readonly ValueSetting<bool> MovementInterpolation = new(true);
    public static readonly ValueSetting<bool> DynamicLighting = new(true);

    // Debug
    public static readonly ValueSetting<bool> ShowEntityNames = new(false);
    public static readonly ValueSetting<bool> DisableHitChecks = new(false);
    
    #endregion
    
    public static readonly InputSetting[] InventoryKeys = [InvOne, InvTwo, InvThree, InvFour, InvFive, InvSix, InvSeven, InvEight];

    private static readonly InputSetting[] Inputs;

    private static readonly Dictionary<Scancode, InputSetting> KeyLookup = [];

    private static readonly ButtonSetting[] MouseButtons = [MouseLeft, MouseRight, MouseMiddle, Mouse4, Mouse5];

    private static readonly ReadOnlyDictionary<string, ISettingType> SettingsLookup;

    static Settings() {
        var localFolderPath = Path.CombineAlt(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), LocalFolderName);
        Directory.CreateDirectory(localFolderPath);

        AccountFilePath = Path.CombineAlt(localFolderPath, AccountFileName);
        SettingsFilePath = Path.CombineAlt(localFolderPath, SettingsFileName);

        SettingsLookup = typeof(Settings).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => typeof(ISettingType).IsAssignableFrom(field.FieldType))
            .Select(field => (field.Name, (ISettingType) field.GetValue(null)))
            .ToDictionary().AsReadOnly();

        Inputs = SettingsLookup.Select(pair => pair.Value).OfType<InputSetting>().ToArray();
        RefreshKeys();
    }

    // A key can only do one thing
    public static void UnbindOthers(InputSetting setting) {
        foreach (var other in Inputs) {
            if (other != setting && other.Key == setting.Key) {
                other.Set(Scancode.Unknown);
            }
        }
    }

    // Runs every time a key changes
    public static void RefreshKeys() {
        KeyLookup.Clear();
        foreach (var input in Inputs) {
            if (input.Key != Scancode.Unknown) {
                KeyLookup.TryAdd(input.Key, input);
            }
        }
    }

    // These return null if there's no setting for it
    public static InputSetting GetInput(Scancode key) => KeyLookup.GetValueOrDefault(key);

    public static InputSetting GetInput(MouseButton button) => MouseButtons[button - MouseButton.Button1].Input;

    public static InputSetting GetInput(string name) => SettingsLookup.GetValueOrDefault(name) as InputSetting;

    public static ButtonSetting GetSetting(ControllerButton button) => button switch {
        ControllerButton.South => ControllerSouth,
        ControllerButton.East => ControllerEast,
        ControllerButton.West => ControllerWest,
        ControllerButton.North => ControllerNorth,
        ControllerButton.Select => ControllerSelect,
        ControllerButton.LeftShoulder => ControllerLeftShoulder,
        ControllerButton.RightShoulder => ControllerRightShoulder,
        ControllerButton.LeftTrigger => ControllerLeftTrigger,
        ControllerButton.RightTrigger => ControllerRightTrigger,
        ControllerButton.LeftStick => ControllerLeftStick,
        ControllerButton.RightStick => ControllerRightStick,
        ControllerButton.DPadUp => ControllerDPadUp,
        ControllerButton.DPadDown => ControllerDPadDown,
        ControllerButton.DPadLeft => ControllerDPadLeft,
        ControllerButton.DPadRight => ControllerDPadRight,
        ControllerButton.Touchpad => ControllerTouchpad,
        ControllerButton.Share => ControllerShare,
        ControllerButton.LeftPaddle1 => ControllerLeftPaddle1,
        ControllerButton.LeftPaddle2 => ControllerLeftPaddle2,
        ControllerButton.RightPaddle1 => ControllerRightPaddle1,
        ControllerButton.RightPaddle2 => ControllerRightPaddle2,
        _ => null
    };

    public static ButtonSetting GetQuickAction(ControllerButton button) => button switch {
        ControllerButton.West => QuickWest,
        ControllerButton.South => QuickSouth,
        ControllerButton.East => QuickEast,
        ControllerButton.North => QuickNorth,
        _ => null
    };

    public static string GetName(InputSetting input) => SettingsLookup.FirstOrDefault(pair => pair.Value == input).Key;

    public static float GetMasterVolume() => PlayMaster ? MasterVolume : 0;
    
    public static float GetMusicVolume() => PlayMusic ? MusicVolume : 0;

    public static float GetSfxVolume() => PlaySfx ? SfxVolume : 0;
    
    #region SettingParsing
    
    public static void LoadSettings() {
        LoadLocalAccount();
        try {
            TryLoadSettings();
        } catch (Exception e) {
            Logger.Log(LogLevel.Error, $"Error loading settings: {e.Message}");
        }
        SaveSettings();
    }
    
    private static void TryLoadSettings() {
        if (!File.Exists(SettingsFilePath)) {
            Logger.Log(LogLevel.Trace, "Settings file not found.");
            return;
        }
        
        var settingsXml = new XmlDocument();
        settingsXml.LoadXml(File.ReadAllText(SettingsFilePath));

        var settingsRoot = settingsXml.DocumentElement;
        if (settingsRoot == null) {
            Logger.Log(LogLevel.Warning, "Settings file is empty.");
            return;
        }
        
        var count = 0;
        foreach (var (key, setting) in SettingsLookup) {
            var tag = settingsRoot[key];

            if (tag == null) {
                continue;
            }
            
            try {
                setting.Deserialize(tag.InnerText);
                count++;
            } catch (Exception e) {
                Logger.Log(LogLevel.Warning, $"Error loading setting {key}: {e.Message}");
            }
        }
        
        Logger.Log(LogLevel.Trace, $"Loaded {count} of {SettingsLookup.Count} settings, {SettingsLookup.Count - count} reset to default");
    }

    public static void SaveSettings() {
        var xml = new XmlDocument();
        var root = xml.CreateElement("Settings");
        xml.AppendChild(root);

        var count = 0;
        foreach (var (key, setting) in SettingsLookup) {
            var tag = xml.CreateElement(key);
            try {
                tag.InnerText = setting.Serialize();
            } catch (Exception e) {
                Logger.Log(LogLevel.Warning, $"Error saving setting {key}: {e.Message}");
                continue;
            }
            root.AppendChild(tag);
            count++;
        }
        
        try {
            xml.Save(SettingsFilePath);
            Logger.Log(LogLevel.Trace, $"Saved {count} of {SettingsLookup.Count} settings");
        } catch (Exception e) {
            Logger.Log(LogLevel.Error, $"Failed to save settings: {e}");
        }
    }
    
    #endregion
    
    #region LocalAccountParsing
    
    public static void LoadLocalAccount() {
        if (!File.Exists(AccountFilePath)) {
            Logger.Log(LogLevel.Debug, "No local account data found");
            return;
        }

        string text;
        try {
            text = File.ReadAllText(AccountFilePath);
        } catch (Exception e) {
            Logger.Log(LogLevel.Error, $"Failed to read to file {AccountFilePath}: {e.Message}");
            return;
        }
        
        var xml = XDocument.Parse(text);
        var info = xml.Root?.Elements().ToDictionary(e => e.Name.LocalName, e => e.Value);
        
        if (info == null) {
            Logger.Log(LogLevel.Debug, "Failed to parse local account data");
            return;
        }

        var loadedUser = info.TryGetValue("Username", out var username) && !string.IsNullOrWhiteSpace(username);
        var loadedPass = info.TryGetValue("Password", out var password) && !string.IsNullOrWhiteSpace(password);

        if (username == string.Empty && password == string.Empty) {
            Logger.Log(LogLevel.Debug, "No local account data");
            return;
        }

        if (!loadedUser || !loadedPass) {
            Logger.Log(LogLevel.Debug, "Incomplete/Invalid local account data");
            return;
        }

        var data = new byte[(password.Length * 3 + 3) / 4];
        
        if (!Convert.TryFromBase64String(password, data.AsSpan(), out var count)) {
            Logger.Log(LogLevel.Error, "Invalid Base64 encoding on password");
            return;
        }

        GlobalData.Add(new LoginData(username, Encoding.UTF8.GetString(data.AsSpan(0, count))));
    }

    public static void SaveLocalAccount() {
        var data = GlobalData.Get<LoginData>() ?? LoginData.Default;
        
        var bytes = new byte[Encoding.UTF8.GetByteCount(data.Password.AsSpan())];
        if (!Encoding.UTF8.TryGetBytes(data.Password.AsSpan(), bytes.AsSpan(), out var byteCount)) {
            Logger.Log(LogLevel.Error, "Failed to get password bytes");
            return;
        }

        var chars = new char[4 * (data.Password.Length + 2) / 3];
        if (!Convert.TryToBase64Chars(bytes.AsSpan(0, byteCount), chars.AsSpan(), out var charCount)) {
            Logger.Log(LogLevel.Error, "Failed to Base64 encode password");
            return;
        }

        var username = data.Username;
        var password = new string(chars.AsSpan(0, charCount));

        var tags = new Dictionary<string, string>{{"Username", username}, {"Password", password}};
        var xml = new XDocument(new XElement("Account", tags.Select(kvp => new XElement(kvp.Key, kvp.Value))));

        try {
            xml.Save(AccountFilePath);
        } catch (Exception e) {
            Logger.Log(LogLevel.Error, $"Failed to write to file {AccountFilePath}: {e.Message}");
        }
    }
    
    #endregion
}

#region SettingTypes

public interface ISettingType {
    string Serialize();
    void Deserialize(string str);
    void ResetToDefault();
}

public class InputSetting(Scancode def = Scancode.Unknown) : ISettingType {
    
    public Scancode Key {
        get;
        private set {
            field = value;
            Settings.RefreshKeys();
        }
    } = def;

    private readonly Scancode _default = def;

    public void Set(Scancode key) => Key = key;

    public bool Equals(Scancode key) => key == Key;

    public string Serialize() => $"{Key}";

    public void Deserialize(string str) => Key = Enum.Parse<Scancode>(str);

    public void ResetToDefault() {
        Key = _default;
    }
    
    public override string ToString() => $"{Key}";
}

// A mouse or controller button that does the same as a key
public class ButtonSetting(InputSetting def = null) : ISettingType {

    private const string None = "None";

    public InputSetting Input { get; private set; } = def; // null = none

    private readonly InputSetting _default = def;

    public void Set(InputSetting input) => Input = input;

    public string Serialize() => Settings.GetName(Input) ?? None;

    public void Deserialize(string str) => Input = str == None ? null : Settings.GetInput(str) ?? _default;

    public void ResetToDefault() => Input = _default;
}

public class ValueSetting<T>(T def = default) : ISettingType {

    public T Value = def;

    private readonly T _default = def;

    public string Serialize() {
        if (!IsNumericType<T>() && !typeof(T).IsEnum && typeof(T) != typeof(string) && typeof(T) != typeof(char)) {
            throw new NotSupportedException($"Type '{typeof(T).Name}' not supported");
        }
        return $"{Value}";
    }

    public void Deserialize(string str) {
        if (typeof(T).IsEnum) {
            Value = (T) Enum.Parse(typeof(T), str);
        } else if (typeof(T) == typeof(string)) {
            Value = (T) (object) str;
        } else if (typeof(T) == typeof(char)) {
            Value = (T) (object) str[0];
        } else if (IsNumericType<T>()) {
            Value = (T) Convert.ChangeType(str, typeof(T));
        } else {
            throw new NotSupportedException($"Type '{typeof(T).Name}' not supported");
        }
    }

    public T Get() => Value;

    public void Set(T value) => Value = value;

    public void ResetToDefault() => Value = _default;

    public static implicit operator T(ValueSetting<T> valueSetting) => valueSetting.Value;

    private static bool IsNumericType<TValue>() => Type.GetTypeCode(typeof(TValue)) switch { TypeCode.Boolean or TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal => true, _ => false };

    public override string ToString() => $"{Value}";
}

#endregion