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

    private DisplayObject _leftClickTarget;
    private DisplayObject _middleClickTarget;
    private DisplayObject _rightClickTarget;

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
            CurrentHighestSprite.DispatchEvent(new MouseEvent(MouseEvent.MouseOver, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown()));
            _lastHighestSprite.DispatchEvent(new MouseEvent(MouseEvent.MouseOut, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown()));
            _lastHighestSprite = CurrentHighestSprite;
        }

        CurrentHighestSprite = this;

        BroadcastEvent(_cachedEnterFrame);
        HandleFinishedTasks();
        Update(false, ObjectState.Default, DisplayState.Default);
    }

    protected override bool CustomHitbox(Vector2i pos) => true;

    public new void Draw() {
        SpriteRender.StartDraw();
        base.Draw();
        SpriteRender.EndDraw();
    }
    
    internal void SetFocus(bool focus) {
        if (!focus) {
            // Releases are never reported without focus. No KeyUp for them, an option waiting for a key would take it
            _keyboard = default;
        }

        DispatchEvent(new Event(focus ? Event.Activate : Event.Deactivate));
    }

    internal void SetKeyDown(Key key, Scancode scancode) {
        if (_keyboard.SetKeyDown(scancode)) {
            DispatchEvent(new KeyboardEvent(KeyboardEvent.KeyDown, key, scancode, _keyboard.IsCtrlDown(), _keyboard.IsShiftDown(), _keyboard.IsAltDown()));
        }

        if (_manualTextInput.OnManualTextInputDown(key, GameTime.TotalMs)) {
            TextInput.ActiveInput?.OnManualTextInput(key);
        }
    }

    internal void SetKeyUp(Key key, Scancode scancode) {
        if (_keyboard.SetKeyUp(scancode)) {
            DispatchEvent(new KeyboardEvent(KeyboardEvent.KeyUp, key, scancode, _keyboard.IsCtrlDown(), _keyboard.IsShiftDown(), _keyboard.IsAltDown()));
        }
        
        _manualTextInput.OnManualTextInputUp(key);
    }

    internal void SetMouseButtonDown(MouseButton button) {
        if (!_mouse.SetButtonDown(button)) {
            DispatchMouseEvent(button.AsEventType(false)); // it was released outside of the window
        }

        switch (button) {
            case MouseButton.Button1: _leftClickTarget = _lastHighestSprite; break;
            case MouseButton.Button2: _rightClickTarget = _lastHighestSprite; break;
            case MouseButton.Button3: _middleClickTarget = _lastHighestSprite; break;
        }
            
        DispatchMouseEvent(button.AsEventType(true));
    }
    
    internal void SetMouseButtonUp(MouseButton button) {
        if (!_mouse.SetButtonUp(button)) {
            return;
        }
        
        DispatchMouseEvent(button.AsEventType(false));

        switch (button) {
            case MouseButton.Button1 when _leftClickTarget == _lastHighestSprite:
                if (TextInput.ActiveInput != null && _lastHighestSprite != TextInput.ActiveInput) {
                    TextInput.ActiveInput.UnFocus();
                }
                DispatchMouseEvent(MouseEvent.LeftClick);
                break;
            case MouseButton.Button2 when _rightClickTarget == _lastHighestSprite: DispatchMouseEvent(MouseEvent.RightClick); break;
            case MouseButton.Button3 when _middleClickTarget == _lastHighestSprite: DispatchMouseEvent(MouseEvent.MiddleClick); break;
        }
    }

    internal void SetMouseScroll(Vector2 delta) {
        _mouse.SetScrollDelta(delta);

        if (delta.X != 0) {
            DispatchMouseEvent(MouseEvent.ScrollHorizontal);
        }

        if (delta.Y != 0) {
            DispatchMouseEvent(MouseEvent.ScrollVertical);
        }
    }

    internal void SetMousePosition(Vector2 position) {
        _mouse.SetPosition(position);
        DispatchMouseEvent(MouseEvent.MouseMove);
    }

    private void DispatchMouseEvent(EventType<MouseEvent> type) {
        if (_lastHighestSprite is null) {
            return;
        }

        var args = new MouseEvent(type, _mouse.GetMousePosition(), _mouse.GetScrollDelta(), _keyboard.IsShiftDown(), _keyboard.IsCtrlDown(), _keyboard.IsAltDown());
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