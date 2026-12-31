using System.Collections.Generic;
using System.Linq;
using Alloy.Common;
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

    internal ITextInput ActiveInput => Focus as ITextInput;

    private readonly FocusOutline _focusOutline = new();
    private bool _isFocusPressed;
    private bool _isKeyDefaultPrevented;
    private Scancode? _ignoredTextKey; // its text comes after the key press

    private readonly DisplayObject[] _clickTargets = new DisplayObject[5]; // one for each button, OpenTK only reports 5 on Windows and Linux

    internal Stage() {
        base.MouseEnabled = true;
        base.MouseChildren = true;
        base.HitboxType = CollisionType.Custom;
        SetStageReference(this);

        _lastHighestSprite = this;
        CurrentHighestSprite = this;
    }

    internal void SetSize(Vector2i dim, Vector2 scale) {
        StageWidth = dim.X;
        StageHeight = dim.Y;
        ScreenScale = scale;
    }
    
    public void Update(GameTime gameTime) {
        GameTime = gameTime;
        GTween.Update(gameTime);
        Timer.Update(gameTime);

        if (CurrentHighestSprite != _lastHighestSprite) {
            using var _ = AlloyTrace.Measure(UiLibEvents.Hover);
            _lastHighestSprite.DispatchEvent(new MouseEvent(MouseEvent.MouseOut, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown()));
            CurrentHighestSprite.DispatchEvent(new MouseEvent(MouseEvent.MouseOver, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown()));
            _lastHighestSprite = CurrentHighestSprite;
        }

        CurrentHighestSprite = this;

        using (AlloyTrace.Measure(UiLibEvents.EnterFrame)) {
            BroadcastEvent(_cachedEnterFrame);
        }

        HandleFinishedTasks();

        using (AlloyTrace.Measure(UiLibEvents.UpdateTree)) {
            Update(false, ObjectState.Default, DisplayState.Default);
        }

        _focusOutline.Visible = IsFocusVisible && Focus is { FocusRect: true, IsShown: true };
        if (_focusOutline.Visible) {
            _focusOutline.Follow(Focus, ScreenScale);
        }
    }

    protected override bool CustomHitbox(Vector2i pos) => true;

    public new void Draw() {
        using var _ = AlloyTrace.Measure(UiLibEvents.DrawTree);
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

        var target = args.IsDefaultPrevented ? Focus : FocusFinder.Find(GetFocusTargets(this), Focus, direction);
        if (target == null) {
            return;
        }

        IsFocusVisible = true;
        Focus = target;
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

    private static List<DisplayObject> GetFocusTargets(DisplayObject root) {
        var targets = new List<DisplayObject>();
        root.CollectFocusTargets(targets);
        return targets;
    }

    internal void OnModalAdded(DisplayObject modal, DisplayObject focusBefore) {
        modal.FocusBefore = focusBefore;
        if (Focus != null && !Focus.IsInside(modal)) {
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

    private bool IsPressKey(Key key) => (key is Key.Return or Key.KeypadEnter or Key.Space) && ActiveInput == null && !_keyboard.IsAltDown();

    #endregion

    internal void SetActive(bool active) {
        if (!active) {
            // Releases are never reported without focus. No KeyUp for them, an option waiting for a key would take it
            _keyboard = default;
            _ignoredTextKey = null;
            _isFocusPressed = false;
        }

        DispatchEvent(new Event(active ? Event.Activate : Event.Deactivate));
    }

    internal void SetKeyDown(Key key, Scancode scancode) {
        if (_keyboard.SetKeyDown(scancode)) {
            var previousInput = ActiveInput;
            var args = new KeyboardEvent(KeyboardEvent.KeyDown, key, scancode, _keyboard.IsCtrlDown(), _keyboard.IsShiftDown(), _keyboard.IsAltDown());
            DispatchEvent(args);
            _ignoredTextKey = ActiveInput != previousInput ? scancode : null; // a hotkey that opens a text box isn't meant for it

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

    internal void SetTextInput(System.ReadOnlySpan<char> text) {
        if (_ignoredTextKey == null) {
            ActiveInput?.OnTextInput(text);
        }
    }

    internal void SetKeyUp(Key key, Scancode scancode) {
        if (scancode == _ignoredTextKey) {
            _ignoredTextKey = null;
        }

        if (_keyboard.SetKeyUp(scancode)) {
            DispatchEvent(new KeyboardEvent(KeyboardEvent.KeyUp, key, scancode, _keyboard.IsCtrlDown(), _keyboard.IsShiftDown(), _keyboard.IsAltDown()));
        }
        
        _manualTextInput.OnManualTextInputUp(key);

        if (IsPressKey(key)) {
            ReleaseFocus();
        }
    }
    
    private void HideFocus() {
        IsFocusVisible = false;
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

        if (_clickTargets[button - MouseButton.Button1] != _lastHighestSprite || !_lastHighestSprite.AcceptsClicks) {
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