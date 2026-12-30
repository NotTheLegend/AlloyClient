using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Testing;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using Alloy.Engine;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Logging;
using AlloyClient.Ui.Components.Panels;
using AlloyClient.Ui.Options;
using Microsoft.Extensions.Logging;

namespace AlloyClient.Game.Components;

public sealed class UserInput : DisplayObject {

    public static readonly SingleSignal<Overlay> OpenOverlay = new();

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(UserInput));

    private static readonly EventType<MouseEvent>[] MouseDownEvents = [MouseEvent.LeftDown, MouseEvent.RightDown, MouseEvent.MiddleDown, MouseEvent.Button4Down, MouseEvent.Button5Down];

    private static readonly EventType<MouseEvent>[] MouseUpEvents = [MouseEvent.LeftUp, MouseEvent.RightUp, MouseEvent.MiddleUp, MouseEvent.Button4Up, MouseEvent.Button5Up];

    private static Vector2 _mousePosition;
    
    private static bool _windowFocus;

    private static bool _manualFocus = true;

    private bool _shooting;

    private bool _autoFire;

    private bool _abilityPressed; // stays until the next update, the key could already be up by then
    private bool _abilityDown;
    private bool _abilityUsed; // only once each time the key is pressed

    private int _rotateRight;
    private int _rotateLeft;

    private int _moveRight;
    private int _moveLeft;
    private int _moveDown;
    private int _moveUp;

    public UserInput() {
        AddEventListener(Event.AddedToStage, AddedToStage);
        AddEventListener(Event.RemovedFromStage, RemovedFromStage);
    }

    private void AddedToStage() {
        OpenOverlay.Set(OnOpenOverlay);
        SetManualFocus(true); // the last game can end with a menu open

        Stage.AddEventListener(Event.Deactivate, ClearInput);
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.AddEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        
        foreach (var type in MouseDownEvents) {
            Stage.AddEventListener(type, OnMouseDown);
        }
        foreach (var type in MouseUpEvents) {
            Stage.AddEventListener(type, OnMouseUp);
        }
        Stage.AddEventListener(MouseEvent.ScrollVertical, OnScroll);
        Stage.AddEventListener(MouseEvent.MouseMove, OnMouseMove);
    }
    
    private void RemovedFromStage() {
        OpenOverlay.Remove();

        Stage.RemoveEventListener(Event.Deactivate, ClearInput);
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.RemoveEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        
        foreach (var type in MouseDownEvents) {
            Stage.RemoveEventListener(type, OnMouseDown);
        }
        foreach (var type in MouseUpEvents) {
            Stage.RemoveEventListener(type, OnMouseUp);
        }
        Stage.RemoveEventListener(MouseEvent.ScrollVertical, OnScroll);
        Stage.RemoveEventListener(MouseEvent.MouseMove, OnMouseMove);
    }
    
    public static void SetWindowFocus(bool focus) => _windowFocus = focus;

    public static void SetManualFocus(bool focus) => _manualFocus = focus;

    private void OnOpenOverlay(Overlay overlay) {
        ClearMovement();
        SetManualFocus(false);
        OverlayManager.Set(overlay);
    }

    public static void EscapeToNexus() {
        if (GameScreen.GameSprite.LeaveTestMap()) {
            return;
        }

        if (Map.Name == Const.NexusName || Client.IsReconnecting) {
            return;
        }

        Client.QueuePacket(Escape.CreatePacket());
        Client.IsReconnecting = true;
    }

    private static bool IsInputDisabled() => !(_windowFocus && _manualFocus);

    private bool IsOverHud(Vector2i position) => position.X > Stage.StageWidth - HudView.HudWidth * Stage.ScreenScale.X;

    private void OnMouseDown(MouseEvent args) {
        if (IsOverHud(args.Coords)) {
            return; // discard any events outside game area
        }

        OnButtonDown(Settings.GetInput(args.Button));
    }

    private void OnButtonDown(InputSetting key) {
        OnInputDown(key);

        if (key == Settings.FullscreenKey && !IsInputDisabled()) { // the key itself works on every screen
            ScreenManager.ToggleFullscreen();
        }
    }

    private void OnMouseUp(MouseEvent args) => OnInputUp(Settings.GetInput(args.Button));
    
    private void OnMouseMove(MouseEvent args) => _mousePosition = new Vector2(args.Coords.X, args.Coords.Y);

    public void ClearInput() {
        ClearMovement();
        _autoFire = false;
        _shooting = false;
        _abilityPressed = false;
        _abilityDown = false;
    }
    
    public void ClearMovement() {
        _rotateLeft = 0;
        _rotateRight = 0;
        _moveUp = 0;
        _moveDown = 0;
        _moveLeft = 0;
        _moveRight = 0;
        Map.LocalPlayer?.SetRelativeMovement(0, 0, 0);
    }

    public void Update(in GameTime gameTime, in Camera camera) {
        UpdateAbility(gameTime, camera);

        if (IsInputDisabled() || !(_shooting || _autoFire)) {
            return;
        }
        
        var pos = camera.ScreenToWorld(_mousePosition, Stage.Dimensions);
        var dX = pos.X - Map.LocalPlayer.Position.X;
        var dY = pos.Y - Map.LocalPlayer.Position.Y;
        var angle = MathF.Atan2(dY, dX);
        
        Map.LocalPlayer.Shoot(angle, gameTime);
    }

    // Keeps trying while the key is down, until there's enough mp and the cooldown is over
    private void UpdateAbility(in GameTime gameTime, in Camera camera) {
        if ((_abilityPressed || _abilityDown) && !_abilityUsed && !IsInputDisabled()) {
            _abilityUsed = Map.LocalPlayer.UseAbility(camera.ScreenToWorld(_mousePosition, Stage.Dimensions).Xy, gameTime.TotalMs, _abilityPressed);
        }

        _abilityPressed = false;
        if (_abilityDown) {
            return;
        }

        if (_abilityUsed) {
            Map.LocalPlayer.ReleaseAbility(camera.ScreenToWorld(_mousePosition, Stage.Dimensions).Xy);
        }

        _abilityUsed = false;
    }

    private void SetPlayerMovement() {
        if (Map.LocalPlayer == null) return;
        
        if (IsInputDisabled()) {
            Map.LocalPlayer.SetRelativeMovement(0, 0, 0);
            return;
        }
        
        Map.LocalPlayer.SetRelativeMovement(_rotateRight - _rotateLeft, _moveRight - _moveLeft, _moveDown - _moveUp);
    }

    private void OnScroll(MouseEvent args) {
        if (IsInputDisabled()) return;
        if (Map.LocalPlayer == null) return;
        
        if (args.ShiftKey) {
            Settings.CameraZoom.Set(Math.Clamp(Settings.CameraZoom + 0.1f * args.VerticalDelta, Settings.MinCameraZoom, Settings.MaxCameraZoom));
            Logger.Log(LogLevel.Information, $"Camera zoom: {Settings.CameraZoom.Value}");
        } else {
            Minimap.OnZoom.Dispatch((int)args.VerticalDelta);
        }
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (!IsInputDisabled()) {
            args.PreventDefault();
        }

        OnInputDown(Settings.GetInput(args.Code));
    }

    private void OnKeyUp(KeyboardEvent args) => OnInputUp(Settings.GetInput(args.Code));

    private void OnInputDown(InputSetting key) {
        if (IsInputDisabled() || Map.LocalPlayer == null)
            return;

        switch (true) {
            case true when Settings.AllowRotation && key == Settings.RotateLeft:
                _rotateLeft = 1;
                break;
            case true when Settings.AllowRotation && key == Settings.RotateRight:
                _rotateRight = 1;
                break;
            case true when key == Settings.MoveUp:
                _moveUp = 1;
                break;
            case true when key == Settings.MoveDown:
                _moveDown = 1;
                break;
            case true when key == Settings.MoveLeft:
                _moveLeft = 1;
                break;
            case true when key == Settings.MoveRight:
                _moveRight = 1;
                break;
            case true when key == Settings.AutoFire:
                _autoFire = !_autoFire;
                break;
            case true when key == Settings.PrimaryWeapon:
                _shooting = true;
                break;
            case true when key == Settings.Special:
                _abilityPressed = true;
                _abilityDown = true;
                break;
            case true when key == Settings.Escape:
                EscapeToNexus();
                break;
            case true when key == Settings.Interact:
                if (Client.IsReconnecting)
                    break;
                Panel.OnInteract.Dispatch();
                break;
            case true when key == Settings.ResetCameraAngle:
                Settings.CameraAngle.Set(Settings.DefaultCameraAngle);
                break;
            case true when key == Settings.CenterPlayerKey:
                Settings.CenterPlayer.Set(!Settings.CenterPlayer);
                break;
            case true when key == Settings.ResetMScale:
                Settings.CameraZoom.ResetToDefault();
                break;
            case true when key == Settings.MinimapZoomIn:
                Minimap.OnZoom.Dispatch(1);
                break;
            case true when key == Settings.MinimapZoomOut:
                Minimap.OnZoom.Dispatch(-1);
                break;
            case true when key == Settings.PerformanceStats:
                Settings.ShowPerformanceStats.Set(!Settings.ShowPerformanceStats);
                break;
            case true when key == Settings.ToggleBars:
                Settings.ShownBars.Set(Settings.ShownBars.Value == BarFilter.None ? BarFilter.All : BarFilter.None);
                break;
            case true when key == Settings.SetBagPriority:
                Settings.BagPriority.Set(!Settings.BagPriority);
                Player.AddServerLine(Settings.BagPriority ? "Bags now go before anything else that's nearby." : "Bags no longer have priority.");
                break;
            case true when key == Settings.Options:
                OnOpenOverlay(new OptionsView());
                break;
            case true when key == Settings.CharacterStats:
                OnOpenOverlay(new CharacterStatsView());
                break;
            case true when key == Settings.ItemMenu && AccountData.HasCreativeRank:
                OnOpenOverlay(new ItemMenuView());
                break;
            case true when key == Settings.GraphicsTest && AccountData.HasAdminRank:
                OnOpenOverlay(new GraphicsTestView());
                break;
            // Inventory //
            case true when Settings.InventoryKeys.Contains(key):
                ItemTile.UseSlot(Array.IndexOf(Settings.InventoryKeys, key));
                break;
            case true when key == Settings.HealthPotion:
                if (Map.LocalPlayer.Hp < Map.LocalPlayer.MaxHp) {
                    ItemUse.UseHealthPotion(Map.LocalPlayer);
                }
                break;
            case true when key == Settings.MagicPotion:
                if (Map.LocalPlayer.Mp < Map.LocalPlayer.MaxMp) {
                    ItemUse.UseMagicPotion(Map.LocalPlayer);
                }
                break;
            case true when key == Settings.SwitchTabs:
                TabStrip.OnSwitchTab.Dispatch();
                break;
            // Chat //
            case true when key == Settings.Chat:
                ClearMovement();
                ChatBox.OnChatOpen.Dispatch("");
                break;
            case true when key == Settings.ChatCommand:
                ClearMovement();
                ChatBox.OnChatOpen.Dispatch("/");
                break;
            case true when key == Settings.TellKey:
                ClearMovement();
                ChatBox.OnChatOpen.Dispatch("/tell ");
                break;
            case true when key == Settings.GuildChat:
                ClearMovement();
                ChatBox.OnChatOpen.Dispatch("/g ");
                break;
            case true when key == Settings.PartyChat:
                ClearMovement();
                ChatBox.OnChatOpen.Dispatch("/p ");
                break;
            case true when key == Settings.ChatHistoryUp:
                ChatBox.OnChatHistoryUp.Dispatch();
                break;
            case true when key == Settings.ChatHistoryDown:
                ChatBox.OnChatHistoryDown.Dispatch();
                break;
        }
        
        SetPlayerMovement();
    }
    
    private void OnInputUp(InputSetting key) {
        if (key == Settings.PrimaryWeapon) {
            _shooting = false;
            return;
        }

        if (key == Settings.Special) {
            _abilityDown = false;
            return;
        }

        if (IsInputDisabled() || Map.LocalPlayer == null)
            return;

        switch (true) {
            case true when key == Settings.RotateLeft:
                _rotateLeft = 0;
                break;
            case true when key == Settings.RotateRight:
                _rotateRight = 0;
                break;
            case true when key == Settings.MoveUp:
                _moveUp = 0;
                break;
            case true when key == Settings.MoveDown:
                _moveDown = 0;
                break;
            case true when key == Settings.MoveLeft:
                _moveLeft = 0;
                break;
            case true when key == Settings.MoveRight:
                _moveRight = 0;
                break;
        }
        
        SetPlayerMovement();
    }
}