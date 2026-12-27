using System;
using System.Collections.Generic;
using System.Linq;
using Alloy.Engine;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Input;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using OpenTK.Mathematics;
using OpenTK.Platform;
using MouseState = Alloy.UiLib.Input.MouseState;

namespace Alloy.UiLib.Core;

/// <summary>
/// This is the layer zero sprite that provides access to sprites internal Update/Draw functions, there can only be one
/// </summary>
public sealed class Stage : DisplayContainer {
    
    private const double FocusRepeatDelay = 400;
    private const double FocusRepeatInterval = 100;
    private const float CursorSpeed = 1.2f; // pixels per ms with the right stick pushed all the way

    private readonly Event _cachedEnterFrame = new Event(Event.EnterFrame);

    #region ReadonlyProperties

    public new int X => base.X;
    public new int Y => base.Y;
    public new int Width => base.Width;
    public new int Height => base.Height;
    public new float ScaleX => base.ScaleX;
    public new float ScaleY => base.ScaleY;
    public new Vector2 Scale => base.Scale;
    public new float Alpha => base.Alpha;
    public new float Rotation => base.Rotation;
    public new bool Visible => base.Visible;
    public new UiAnchor Anchor => base.Anchor;
    public new ColorTransform ColorTransformation => base.ColorTransformation;
    public new bool MouseChildren => base.MouseChildren;
    public new bool MouseEnabled => base.MouseEnabled;
    public new bool TabEnabled => base.TabEnabled;
    public new int TabIndex => base.TabIndex;
    public new bool FocusRect => base.FocusRect;
    public new bool IsModal => base.IsModal;
    public new ScissorRect Scissor => base.Scissor;
    public new CollisionType HitboxType => base.HitboxType;
    
    #endregion

    #region Children

    public new int NumChildren => base.NumChildren;

    public new T AddChild<T>(T child) where T : DisplayObject => base.AddChild(child);

    public new T AddChildAt<T>(T child, int index) where T : DisplayObject => base.AddChildAt(child, index);

    public new bool Contains(DisplayObject child) => base.Contains(child);

    public new DisplayObject GetChildAt(int index) => base.GetChildAt(index);

    public new int GetChildIndex(DisplayObject child) => base.GetChildIndex(child);

    public new T RemoveChild<T>(T child) where T : DisplayObject => base.RemoveChild(child);

    public new DisplayObject RemoveChildAt(int index) => base.RemoveChildAt(index);

    public new void RemoveChildren(int start = 0, int end = int.MaxValue) => base.RemoveChildren(start, end);

    public new void SetChildIndex(DisplayObject child, int index) => base.SetChildIndex(child, index);

    public new void SwapChildren(DisplayObject child1, DisplayObject child2) => base.SwapChildren(child1, child2);

    public new void SwapChildrenAt(int index1, int index2) => base.SwapChildrenAt(index1, index2);

    #endregion
    
    public Vector2 ScreenScale { get; private set; }

    public Vector2i Dimensions => new (StageWidth, StageHeight);
    
    public int StageWidth { get; private set; }
    
    public int StageHeight { get; private set; }
    
    public static GameTime GameTime { get; private set; } // todo: make not static
    
    
    public KeyboardState GetKeyboardState() => _keyboard;
    public ref readonly KeyboardState Keyboard => ref _keyboard;
    private KeyboardState _keyboard;
    private ManualTextInput _manualTextInput;
    
    
    public MouseState GetMouseState() => _mouse;
    public ref readonly MouseState Mouse => ref _mouse;
    private MouseState _mouse;


    public ControllerState GetControllerState() => _controller;
    public ref readonly ControllerState Controller => ref _controller;
    private ControllerState _controller;
    private readonly ControllerReader _controllerReader;
    private bool _isControllerUsed; // it was the last input
    private ControllerButton _repeatButton;
    private double _nextRepeatTime = double.MaxValue;

    public bool IsCursorFree { get; set; } = true; // the right stick moves the cursor, the focus if not
    public Vector2 Cursor => Round(_cursor) == _mouse.GetMousePosition() ? _cursor : _mouse.GetMousePosition();
    private Vector2 _cursor; // the mouse only has whole pixels
    private bool _isCursorUsed; // the controller clicks there instead of on the focus
    private bool _isCursorPressed;

    internal DisplayObject CurrentHighestSprite;
    private DisplayObject _lastHighestSprite;
    
    public DisplayObject Focus {
        get;
        set {
            if (field == value) {
                return;
            }

            var previous = field;
            field = value;
            _isFocusPressed = false;
            if (value == null) {
                IsFocusVisible = false;
            }

            previous?.DispatchEvent(new FocusEvent(FocusEvent.FocusOut));
            if (Focus == value) { // the listener can change it again
                value?.DispatchEvent(new FocusEvent(FocusEvent.FocusIn));
            }
        }
    }
    
    public bool IsFocusVisible { get; private set; }

    public bool IsFocusUsed => _isControllerUsed && !_isCursorUsed; // by a controller, it was the last input

    public DisplayObject Modal => Modals.LastOrDefault();
    internal readonly List<DisplayObject> Modals = [];

    internal TextInput ActiveInput => Focus as TextInput;

    private readonly FocusOutline _focusOutline = new();
    private bool _isFocusPressed;
    private bool _isKeyDefaultPrevented;

    private readonly DisplayObject[] _clickTargets = new DisplayObject[5]; // one for each button, OpenTK only reports 5 on Windows and Linux

    internal Stage() {
        base.MouseEnabled = true;
        base.MouseChildren = true;
        base.HitboxType = CollisionType.Custom;
        SetStageReference(this);

        _lastHighestSprite = this;
        CurrentHighestSprite = this;
        _controllerReader = new ControllerReader(this);
    }

    internal void SetSize(Vector2i dim, Vector2 scale) {
        StageWidth = dim.X;
        StageHeight = dim.Y;
        ScreenScale = scale;
    }
    
    public void Update(GameTime gameTime) {
        GameTime = gameTime;
        _controllerReader.Update();
        UpdateCursor();
        RepeatFocusMove();
        GTween.Update(gameTime);
        Timer.Update(gameTime);

        if (CurrentHighestSprite != _lastHighestSprite) {
            CurrentHighestSprite.DispatchEvent(new MouseEvent(MouseEvent.MouseOver, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown()));
            _lastHighestSprite.DispatchEvent(new MouseEvent(MouseEvent.MouseOut, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown()));
            _lastHighestSprite = CurrentHighestSprite;
        }

        CurrentHighestSprite = this;

        BroadcastEvent(_cachedEnterFrame);
        HandleFinishedTasks();
        Update(false, ObjectState.Default, DisplayState.Default);

        _focusOutline.Visible = IsFocusVisible && Focus is { FocusRect: true, IsShown: true };
        if (_focusOutline.Visible) {
            _focusOutline.Follow(Focus, ScreenScale);
        }
    }

    protected override bool CustomHitbox(Vector2i pos) => true;

    public new void Draw() {
        SpriteRender.StartDraw();
        base.Draw();
        _focusOutline.Draw();
        SpriteRender.EndDraw();
    }

    #region Focus

    /// <summary>
    /// Goes to the first one if nothing has the focus yet
    /// </summary>
    public void MoveFocus(FocusDirection direction) {
        var args = new FocusEvent(FocusEvent.FocusMove, direction);
        Focus?.DispatchEvent(args);

        ShowOn(args.IsDefaultPrevented ? Focus : FocusFinder.Find(GetFocusTargets(this), Focus, direction));
    }

    /// <summary>
    /// Goes to the first one inside of the object, or the object itself. False if there's none
    /// </summary>
    public bool ShowFocus(DisplayObject root) => ShowOn(GetFocusTargets(root).FirstOrDefault());

    /// <summary>
    /// False if there's nothing at the position that can have the focus
    /// </summary>
    public bool ShowFocusAt(DisplayObject root, Vector2i position) => ShowOn(GetFocusTargets(root).FindLast(target => target.GetBounds(null).ContainsInclusive(position)));

    private bool ShowOn(DisplayObject target) {
        if (target == null) {
            return false;
        }

        IsFocusVisible = true;
        _isCursorUsed = false;
        Focus = target;
        return true;
    }

    public void PressFocus() => _isFocusPressed = IsFocusVisible && Focus is { TabEnabled: true, MouseEnabled: true } && GetFocusTargets(this).Contains(Focus);

    /// <summary>
    /// Clicks the focus if it's still the one that was pressed
    /// </summary>
    public void ReleaseFocus() {
        if (!_isFocusPressed) {
            return;
        }

        _isFocusPressed = false;
        var bounds = Focus.GetBounds(null);
        var center = (bounds.Min + bounds.Max) / 2;
        Focus.DispatchEvent(new MouseEvent(MouseEvent.LeftClick, center, shiftKey: _keyboard.IsShiftDown(), ctrlKey: _keyboard.IsCtrlDown(), altKey: _keyboard.IsAltDown()));
    }

    /// <summary>
    /// Closes the open modal, or whatever the listener on the stage does if there's none
    /// </summary>
    public void Cancel() {
        if (Modal is not DisplayContainer { IsUsable: false }) { // it could be closing already
            (Modal ?? this).DispatchEvent(new Event(Event.Cancel));
        }
    }

    private static List<DisplayObject> GetFocusTargets(DisplayObject root) {
        var targets = new List<DisplayObject>();
        root.CollectFocusTargets(targets);
        return targets;
    }

    internal void OnModalAdded(DisplayObject modal, DisplayObject focusBefore) {
        modal.FocusBefore = focusBefore;
        if (Focus == null ? IsFocusUsed : !Focus.IsInside(modal)) {
            IsFocusVisible |= IsFocusUsed;
            Focus = IsFocusVisible ? GetFocusTargets(modal).FirstOrDefault() : null;
        }
    }

    internal void TakeFocusFrom(DisplayObject removed) {
        if (Focus != null && Focus.IsInside(removed)) {
            Focus = IsFocusVisible && removed.FocusBefore?.Stage == this ? removed.FocusBefore : null;
        }

        removed.FocusBefore = null;
    }

    private void OnFocusKey(Key key) {
        switch (key) {
            case Key.Tab when !_keyboard.IsCtrlDown() && !_keyboard.IsAltDown():
                MoveFocus(_keyboard.IsShiftDown() ? FocusDirection.Previous : FocusDirection.Next);
                break;
            case Key.UpArrow when IsFocusVisible:
                MoveFocus(FocusDirection.Up);
                break;
            case Key.DownArrow when IsFocusVisible:
                MoveFocus(FocusDirection.Down);
                break;
            case Key.LeftArrow when IsFocusVisible:
                MoveFocus(FocusDirection.Left);
                break;
            case Key.RightArrow when IsFocusVisible:
                MoveFocus(FocusDirection.Right);
                break;
        }
    }

    private void HideFocus() {
        IsFocusVisible = false;
        _isControllerUsed = false;
    }

    private void OnFocusButton(ControllerButton button) {
        if (IsCursorFree && button is >= ControllerButton.RightStickUp and <= ControllerButton.RightStickRight) {
            return;
        }

        var direction = GetFocusDirection(button);
        if (direction != FocusDirection.Next) {
            _repeatButton = button;
            _nextRepeatTime = GameTime.TotalMs + FocusRepeatDelay;
            MoveFocus(direction);
        } else if (button == ConfirmButton) {
            if (_isCursorUsed) {
                PressCursor();
            } else if (Focus == null) {
                MoveFocus(FocusDirection.Next);
            } else if (IsFocusVisible) {
                PressFocus();
            } else {
                IsFocusVisible = true;
            }
        } else if (button is ControllerButton.South or ControllerButton.East) {
            Cancel();
        }
    }

    private void RepeatFocusMove() {
        if (GameTime.TotalMs >= _nextRepeatTime) {
            _nextRepeatTime = GameTime.TotalMs + FocusRepeatInterval;
            MoveFocus(GetFocusDirection(_repeatButton));
        }
    }

    // Next = it's not a direction
    private static FocusDirection GetFocusDirection(ControllerButton button) => button switch {
        ControllerButton.DPadUp or ControllerButton.LeftStickUp or ControllerButton.RightStickUp => FocusDirection.Up,
        ControllerButton.DPadDown or ControllerButton.LeftStickDown or ControllerButton.RightStickDown => FocusDirection.Down,
        ControllerButton.DPadLeft or ControllerButton.LeftStickLeft or ControllerButton.RightStickLeft => FocusDirection.Left,
        ControllerButton.DPadRight or ControllerButton.LeftStickRight or ControllerButton.RightStickRight => FocusDirection.Right,
        _ => FocusDirection.Next
    };

    // A and B are the other way around on switch, A is still the one that confirms
    public ControllerButton ConfirmButton => _controller.Type == ControllerType.Switch ? ControllerButton.East : ControllerButton.South;

    private bool IsPressKey(Key key) => (key is Key.Return or Key.KeypadEnter or Key.Space) && ActiveInput == null && !_keyboard.IsAltDown();

    #endregion

    #region Cursor

    private void UpdateCursor() {
        var stick = _controller.GetRightStick();
        if (!IsCursorFree || stick == Vector2.Zero) {
            return;
        }

        IsFocusVisible = false;
        _isCursorUsed = true;
        _nextRepeatTime = double.MaxValue;

        var position = Cursor + stick * stick.Length * CursorSpeed * (float)GameTime.ElapsedMs * ScreenScale; // slower for small movements
        MoveMouse(Vector2.Clamp(position, Vector2.Zero, Dimensions - Vector2.One));
    }

    /// <summary>
    /// Moves the actual cursor too
    /// </summary>
    public void MoveMouse(Vector2 position) {
        _cursor = position;
        var pixel = Round(position);
        if (pixel == _mouse.GetMousePosition()) {
            return;
        }

        _mouse.SetPosition(pixel); // first, or the event from the window looks like the player moved it
        DispatchMouseEvent(MouseEvent.MouseMove);
        Toolkit.Window.ClientToScreen(UiRender.Window, pixel, out var screenPosition);
        try {
            Toolkit.Mouse.SetGlobalPosition(screenPosition);
        } catch (System.ComponentModel.Win32Exception) { } // windows doesn't allow it with the lock screen or an admin prompt open
    }

    /// <summary>
    /// Holds the left mouse button until the confirm button of the controller is let go
    /// </summary>
    public void PressCursor() {
        _isCursorPressed = true;
        PressMouse(MouseButton.Button1);
    }

    private void ReleaseCursor() {
        if (_isCursorPressed) {
            _isCursorPressed = false;
            SetMouseButtonUp(MouseButton.Button1);
        }
    }

    // Nothing gets clicked
    private void CancelPress() {
        _isFocusPressed = false;
        if (_isCursorPressed) {
            _clickTargets[0] = null;
            ReleaseCursor();
        }
    }

    private static Vector2i Round(Vector2 position) => new((int)MathF.Round(position.X), (int)MathF.Round(position.Y));

    #endregion

    internal void SetActive(bool active) {
        if (!active) {
            // Releases are never reported without focus. No KeyUp for them, an option waiting for a key would take it
            _keyboard = default;
            _controller.Release();
            _nextRepeatTime = double.MaxValue;
            CancelPress();
        }

        DispatchEvent(new Event(active ? Event.Activate : Event.Deactivate));
    }

    internal void SetController(ControllerType type, uint existingButtons) {
        CancelPress();
        for (var button = ControllerButton.South; button <= ControllerButton.RightStickRight; button++) {
            SetControllerButton(button, false);
        }

        _controller = new ControllerState(type, existingButtons);
        DispatchEvent(new ControllerEvent(ControllerEvent.DeviceChanged));
    }

    internal void SetControllerSticks(Vector2 left, Vector2 right) {
        _controller.SetSticks(left, right);
        _isControllerUsed |= left != Vector2.Zero || right != Vector2.Zero;
    }

    internal void SetControllerButton(ControllerButton button, bool isDown) {
        if (!_controller.SetButton(button, isDown)) {
            return;
        }

        if (isDown) {
            _isControllerUsed = true;
            _nextRepeatTime = double.MaxValue;
            var args = new ControllerEvent(ControllerEvent.ButtonDown, button);
            DispatchEvent(args);
            if (!args.IsDefaultPrevented) {
                OnFocusButton(button);
            }
        } else {
            if (button == _repeatButton) {
                _nextRepeatTime = double.MaxValue;
            }

            DispatchEvent(new ControllerEvent(ControllerEvent.ButtonUp, button));
            if (button == ConfirmButton) {
                ReleaseFocus();
                ReleaseCursor();
            }
        }
    }

    internal void SetKeyDown(Key key, Scancode scancode) {
        if (_keyboard.SetKeyDown(scancode)) {
            var args = new KeyboardEvent(KeyboardEvent.KeyDown, key, scancode, _keyboard.IsCtrlDown(), _keyboard.IsShiftDown(), _keyboard.IsAltDown());
            DispatchEvent(args);

            _isKeyDefaultPrevented = args.IsDefaultPrevented;
            if (!_isKeyDefaultPrevented && IsPressKey(key)) {
                PressFocus();
            }
        }

        if (_manualTextInput.OnManualTextInputDown(key, GameTime.TotalMs)) {
            ActiveInput?.OnManualTextInput(key);
            if (!_isKeyDefaultPrevented) {
                OnFocusKey(key);
            }
        }
    }

    internal void SetKeyUp(Key key, Scancode scancode) {
        if (_keyboard.SetKeyUp(scancode)) {
            DispatchEvent(new KeyboardEvent(KeyboardEvent.KeyUp, key, scancode, _keyboard.IsCtrlDown(), _keyboard.IsShiftDown(), _keyboard.IsAltDown()));
        }
        
        _manualTextInput.OnManualTextInputUp(key);

        if (IsPressKey(key)) {
            ReleaseFocus();
        }
    }

    internal void SetMouseButtonDown(MouseButton button) {
        HideFocus();
        PressMouse(button);
    }

    private void PressMouse(MouseButton button) {
        var types = button.AsEventTypes();
        if (!_mouse.SetButtonDown(button)) {
            DispatchMouseEvent(types.Up, button); // it was released outside of the window
        }

        _clickTargets[button - MouseButton.Button1] = _lastHighestSprite;
        DispatchMouseEvent(types.Down, button);
    }
    
    internal void SetMouseButtonUp(MouseButton button) {
        if (!_mouse.SetButtonUp(button)) {
            return;
        }
        
        var types = button.AsEventTypes();
        DispatchMouseEvent(types.Up, button);

        if (_clickTargets[button - MouseButton.Button1] != _lastHighestSprite) {
            return;
        }

        if (button == MouseButton.Button1 && Focus != null && !_lastHighestSprite.IsInside(Focus)) {
            Focus = null;
        }

        DispatchMouseEvent(types.Click, button);
    }

    internal void SetMouseScroll(Vector2 delta) {
        _mouse.SetScrollDelta(delta);
        HideFocus();

        if (delta.X != 0) {
            DispatchMouseEvent(MouseEvent.ScrollHorizontal);
        }

        if (delta.Y != 0) {
            DispatchMouseEvent(MouseEvent.ScrollVertical);
        }
    }

    internal void SetMousePosition(Vector2 position) {
        var previous = _mouse.GetMousePosition();
        _mouse.SetPosition(position);
        if (_mouse.GetMousePosition() != previous) { // it's also reported when the window changes
            HideFocus();
        }

        DispatchMouseEvent(MouseEvent.MouseMove);
    }

    private void DispatchMouseEvent(EventType<MouseEvent> type, MouseButton button = MouseButton.Button1) {
        if (_lastHighestSprite is null) {
            return;
        }

        var args = new MouseEvent(type, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown(), button);
        _lastHighestSprite.DispatchEvent(args);
    }
    
    private static void BroadcastEvent(Event @event) {
        if (!BroadcastMap.TryGetValue(@event.Type, out var sprites))
            return;
        @event.Phase = EventPhase.Target;
        
        foreach (var sprite in sprites) {
            @event.SetTarget(sprite);
            sprite.DispatchInternal(@event);
            
        }
    }
}