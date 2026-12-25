using System.Collections.Generic;
using System.Linq;
using AlloyClient.Game.Components.Hud;
using AlloyClient.Game.Components.Testing;
using AlloyClient.Game.Components.Hud.Chat;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Game.Components.Options;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;
using Alloy.Engine;
using AlloyClient.Display;
using AlloyClient.Logging;
using AlloyClient.Ui.Components.Panels;
using Microsoft.Extensions.Logging;
using OpenTK.Platform;

namespace AlloyClient.Game.Components;

public sealed class UserInput : DisplayObject {

    private const float MinAimAmount = 0.5f;
    private const float AimDistance = 300; // with the right stick pushed all the way
    private const float AimGlideTime = 30;
    private const double HudFocusHoldTime = 250;

    public static readonly SingleSignal<Overlay> OpenOverlay = new();

    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(UserInput));

    private static readonly EventType<MouseEvent>[] MouseDownEvents = [MouseEvent.LeftDown, MouseEvent.RightDown, MouseEvent.MiddleDown, MouseEvent.Button4Down, MouseEvent.Button5Down];

    private static readonly EventType<MouseEvent>[] MouseUpEvents = [MouseEvent.LeftUp, MouseEvent.RightUp, MouseEvent.MiddleUp, MouseEvent.Button4Up, MouseEvent.Button5Up];

    private static Vector2 _mousePosition;
    
    private static bool _windowFocus;

    private static bool _manualFocus = true;

    private bool _shooting;

    private bool _autoFire;

    private Vector2 _leftStick;

    private readonly Dictionary<ControllerButton, InputSetting> _heldActions = []; // what each button did when it was pressed

    private bool _areQuickActionsHeld;

    private bool _isHudFocused; // the right stick moves through the hud instead of aiming
    private double _hudFocusedAt;

    private bool _isCursorFree; // the right stick moves it like in the menus instead of around the player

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
        Stage.AddEventListener(ControllerEvent.ButtonDown, OnControllerDown);
        Stage.AddEventListener(ControllerEvent.ButtonUp, OnControllerUp);
        Stage.AddEventListener(Event.Cancel, OnCancel);
        Stage.AddEventListener(FocusEvent.FocusMove, OnFocusMove);
        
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
        Stage.IsCursorFree = true;

        Stage.RemoveEventListener(Event.Deactivate, ClearInput);
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.RemoveEventListener(KeyboardEvent.KeyUp, OnKeyUp);
        Stage.RemoveEventListener(ControllerEvent.ButtonDown, OnControllerDown);
        Stage.RemoveEventListener(ControllerEvent.ButtonUp, OnControllerUp);
        Stage.RemoveEventListener(Event.Cancel, OnCancel);
        Stage.RemoveEventListener(FocusEvent.FocusMove, OnFocusMove);
        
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
        ClearController();
        SetManualFocus(false);
        OverlayManager.Set(overlay);
    }

    private static bool IsInputDisabled() => !(_windowFocus && _manualFocus);

    // Keys and the mouse still play with a dialog open, the controller has to be able to close it
    private bool IsControllerInUi() => IsInputDisabled() || Stage.Modal != null;

    private void SetHudFocus(bool isFocused) {
        _isHudFocused = isFocused;
        _hudFocusedAt = Main.GameTime.TotalMs;
        Stage.Focus = null;
        if (isFocused) {
            Stage.MoveFocus(FocusDirection.Next);
        }
    }

    // The bag with the focus can be gone, or the mouse was used
    private void UpdateHudFocus() {
        if (_isHudFocused && IsInputDisabled()) { // the chat has it now
            _isHudFocused = false;
            ItemTile.StopCarrying();
        }

        if (!_isHudFocused || Stage.IsFocusVisible || Stage.Modal != null) {
            return;
        }

        if (Stage.IsFocusUsed) {
            Stage.MoveFocus(FocusDirection.Next);
        } else {
            SetHudFocus(false);
        }
    }

    private void SetQuickActions(bool areHeld) {
        _areQuickActionsHeld = areHeld;
        TabStrip.OnQuickActions.Dispatch(areHeld);
    }

    private void OnCancel() {
        if (ItemTile.IsCarrying) {
            ItemTile.DropCarried();
        } else {
            SetHudFocus(false); // also closes the chat
        }
    }

    // The chat would lose the focus to the hud
    private void OnFocusMove(FocusEvent args) {
        if (!_isHudFocused && Stage.Modal == null) {
            args.StopPropagation();
        }
    }

    private void OnControllerDown(ControllerEvent args) {
        if (IsControllerInUi()) {
            return;
        }

        var quickAction = _areQuickActionsHeld ? Settings.GetQuickAction(args.Button) : null;
        if (quickAction == null && _isHudFocused && IsHudButton(args.Button)) {
            if (args.Button == ControllerButton.West && !ItemTile.IsCarrying) {
                (Stage.Focus as ItemTile)?.TakeOrUse();
            }
            return; // the stage does the rest
        }

        args.StopPropagation(); // or it would use the ui as well
        if (quickAction == null && _isCursorFree && args.Button == Stage.ConfirmButton && IsOverHud(Stage.Mouse.GetMousePosition())) {
            Stage.PressCursor();
            return;
        }

        var key = args.Button == ControllerButton.Start ? Settings.Options : (quickAction ?? Settings.GetSetting(args.Button))?.Input;
        _heldActions[args.Button] = key;
        OnButtonDown(key);
    }

    private static bool IsHudButton(ControllerButton button) => button is ControllerButton.South or ControllerButton.East or ControllerButton.West
        or ControllerButton.RightStickUp or ControllerButton.RightStickDown or ControllerButton.RightStickLeft or ControllerButton.RightStickRight;

    private void OnControllerUp(ControllerEvent args) {
        if (_heldActions.Remove(args.Button, out var key)) {
            OnInputUp(key);
        }
    }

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
        ClearController();
        _heldActions.Clear();
        _autoFire = false;
        _shooting = false;
        _abilityPressed = false;
        _abilityDown = false;
    }

    private void ClearController() {
        SetQuickActions(false);
        if (_isHudFocused) {
            SetHudFocus(false);
        }
    }
    
    public void ClearMovement() {
        _rotateLeft = 0;
        _rotateRight = 0;
        _moveUp = 0;
        _moveDown = 0;
        _moveLeft = 0;
        _moveRight = 0;
        _leftStick = Vector2.Zero;
        Map.LocalPlayer?.SetRelativeMovement(0, 0, 0);
    }

    public void Update(in GameTime gameTime, in Camera camera) {
        UpdateSticks(gameTime, camera);
        UpdateHudFocus();
        ItemTile.UpdateCarried(Stage);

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

    private void UpdateSticks(in GameTime gameTime, in Camera camera) {
        var leftStick = IsControllerInUi() ? Vector2.Zero : Stage.Controller.GetLeftStick();
        if (leftStick != _leftStick) {
            _leftStick = leftStick;
            SetPlayerMovement();
        }

        Stage.IsCursorFree = IsControllerInUi() || (_isCursorFree && !_isHudFocused);

        var rightStick = Stage.Controller.GetRightStick();
        if (!Stage.IsCursorFree && !_isHudFocused && rightStick.Length > MinAimAmount) { // or letting it go would pull the cursor back to the player
            var target = camera.WorldToScreen(Map.LocalPlayer.Position, Stage.Dimensions) + rightStick * AimDistance * Stage.ScreenScale;
            Stage.MoveMouse(Vector2.Lerp(Stage.Cursor, target, 1f - MathF.Exp(-(float)gameTime.ElapsedMs / AimGlideTime)));
        }
    }

    // Keeps trying while the key is down, until there's enough mp and the cooldown is over
    private void UpdateAbility(in GameTime gameTime, in Camera camera) {
        if ((_abilityPressed || _abilityDown) && !_abilityUsed && !IsInputDisabled()) {
            _abilityUsed = Map.LocalPlayer.UseAbility(camera.ScreenToWorld(_mousePosition, Stage.Dimensions).Xy, gameTime.TotalMs);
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
        
        Map.LocalPlayer.SetRelativeMovement(_rotateRight - _rotateLeft, _moveRight - _moveLeft + _leftStick.X, _moveDown - _moveUp + _leftStick.Y);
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
            args.StopPropagation(); // or tab and enter would use the ui as well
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
                if (Map.Name == "Nexus" || Client.IsReconnecting)
                    break;
                
                Client.QueuePacket(Escape.CreatePacket());
                Client.IsReconnecting = true;
                break;
            case true when key == Settings.Interact:
                if (Client.IsReconnecting)
                    break;
                Panel.OnInteract.Dispatch();
                break;
            case true when key == Settings.ResetCameraAngle:
                Settings.CameraAngle.Set(Settings.DefaultCameraAngle);
                break;
            case true when key == Settings.Options:
                OnOpenOverlay(new OptionsView());
                break;
            case true when key == Settings.GraphicsTest:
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
            // Controller //
            case true when key == Settings.QuickActions:
                SetQuickActions(true);
                break;
            case true when key == Settings.HudFocus:
                SetHudFocus(!_isHudFocused);
                break;
            case true when key == Settings.FreeCursor:
                _isCursorFree = !_isCursorFree;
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

        if (key == Settings.QuickActions) {
            SetQuickActions(false);
            return;
        }

        if (key == Settings.HudFocus && _isHudFocused && Main.GameTime.TotalMs - _hudFocusedAt > HudFocusHoldTime) {
            SetHudFocus(false); // it was only a quick look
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