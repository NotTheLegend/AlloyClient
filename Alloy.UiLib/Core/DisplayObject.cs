using System;
using System.Collections.Generic;
using Alloy.Common;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Rendering;
using Alloy.UiLib.Utils;
using Microsoft.Extensions.Logging;
using OpenTK.Mathematics;

namespace Alloy.UiLib.Core;

internal struct ObjectState(Vector2i pos, Vector2 scale, float alpha, float rotation, ScissorRect scissor) {
    // !! ONLY ADD DATA THAT ENDS UP IN SHADERS !!

    public static readonly ObjectState Default = new(Vector2i.Zero, Vector2.One, 1f, 0f, ScissorRect.Default);

    public Vector2i Position = pos;
    public Vector2 Scale = scale;
    public float Alpha = alpha;
    public float Rotation = rotation;
    public ScissorRect Scissor = scissor;

    public static ObjectState operator +(ObjectState state, in ObjectState child) {
        state.Position = (child.Position * state.Scale).AsInt() + state.Position;
        state.Scale *= child.Scale;
        state.Alpha *= child.Alpha;
        state.Rotation += child.Rotation;
        if (child.Scissor != ScissorRect.Default) {
            state.Scissor += child.Scissor.ToGlobal(state.Position, state.Scale);
        }
        
        return state;
    }
}

internal struct DisplayState(bool visible, bool mouseChildren) {
    public static readonly DisplayState Default = new(true, true);

    public bool Visible = visible;
    public bool MouseChildren = mouseChildren;

    public static DisplayState operator +(DisplayState state, in DisplayState child) {
        state.Visible = state.Visible && child.Visible;
        state.MouseChildren = state.MouseChildren && child.MouseChildren;
        return state;
    }
}

public abstract class DisplayObject : EventManager {

    private protected static readonly ILogger Logger = UiRender.LogFactory.CreateLogger(nameof(DisplayObject));

    private static readonly AncestorPool AncestorPool = new();

    #region BackingMethods

    private void IsBoundsChange<T>(ref T field, T value) where T : struct, IEquatable<T> {
        if (field.Equals(value)) {
            return;
        }

        field = value;
        DirtyInstance = true;

        Parent?.DoBoundsUpdate();
    }
    
    private void IsInstanceChange<T>(ref T field, T value) where T : struct, IEquatable<T> {
        if (field.Equals(value)) {
            return;
        }

        field = value;
        DirtyInstance = true;
    }

    #endregion

    public int X { get; set => IsBoundsChange(ref field, value); }

    public int Y { get; set => IsBoundsChange(ref field, value); }
    
    public int Width { get => GetDimension(ContentSizeWidth, ScaleX); set => ScaleX = SetScale(ScaleX, ContentSizeWidth, value); }
    
    public int Height { get => GetDimension(ContentSizeHeight, ScaleY); set => ScaleY = SetScale(ScaleY, ContentSizeHeight, value); }

    public float ScaleX { get; set => IsBoundsChange(ref field, value); } = 1.0f; // neg scale mirrors around origin
    
    public float ScaleY { get; set => IsBoundsChange(ref field, value); } = 1.0f;
    
    public Vector2 Scale { get => new(ScaleX, ScaleY); set { ScaleX = value.X; ScaleY = value.Y; } }
    
    public float Alpha { get; set => IsInstanceChange(ref field, Math.Clamp(value, 0f, 1f)); } = 1f;
    
    /// <summary>
    /// In degrees
    /// </summary>
    public float Rotation { get; set => IsInstanceChange(ref field, value); }

    public UiAnchor Anchor { get; set => IsBoundsChange(ref field, value); } = UiAnchor.None;
    
    public bool Visible { get; set => IsInstanceChange(ref field, value); } = true;
    
    public ColorTransform ColorTransformation { get; set => IsInstanceChange(ref field, value); } = ColorTransform.Default;

    public bool MouseEnabled = true;
    
    public bool TabEnabled = false;
    
    public int TabIndex = 0;

    public bool FocusRect = true;
    
    public bool IsModal = false;

    public bool ClampToStage = false;
    
    public DisplayContainer Parent { get; internal set; }
    
    public Stage Stage { get; private set; }

    protected CollisionType HitboxType = CollisionType.Square;

    public ScissorRect Scissor = ScissorRect.Default;
    
    // ======================

    private protected Bounds ContentBounds = Bounds.Zero;

    private protected Vector2i AnchorOffset = Vector2i.Zero;

    private protected bool CanInteract = true;
    
    private int ContentSizeWidth => ContentBounds.Width;
    
    private int ContentSizeHeight => ContentBounds.Height;

    private protected bool DirtyInstance; // Unused, keep for possible future implementation
    private protected ObjectState State;
    private protected DisplayState DisplayState;

    private protected bool _isDragging;
    private protected Vector2i _dragOffset;
    private protected bool _dragUpdatesPosition;
    private protected bool _hasDragBounds;
    private protected Box2i _dragBounds;
    
    internal DisplayObject FocusBefore; // only for modals

    private protected virtual Bounds GetSelfBounds() => Bounds.Zero;

    private protected virtual void DoBoundsUpdate() {
        var bounds = GetSelfBounds();
        if (bounds == ContentBounds) {
            return;
        }

        ContentBounds = bounds;
        Parent?.DoBoundsUpdate();
    }

    private protected SpriteInstanceData CreateInstanceData(TextureType textureId, in Vector4 extra1, in Vector4 extra2) {
        var vertexMatrix = new SpriteVertexMatrix(State.Scale, State.Rotation, State.Position, -AnchorOffset);
        return new SpriteInstanceData(vertexMatrix, new Vector2((float)textureId, State.Alpha), State.Scissor, extra1, extra2, ColorTransformation);
    }
    
    private static int GetDimension(in int size, in float scale) => (int)(size * scale);

    private static float SetScale(in float scale, in int size, in int newSize) {
        if (size == 0 || newSize == 0) { // Avoid div by zero
            return 0;
        }
        
        if (newSize < 0) { // Ignore negative width/height
            return scale;
        }

        return (float)newSize / size;
    }

    internal Bounds GetContentBounds() => Bounds.Scale(ContentBounds, Scale).Translate(GetPositionWithAnchor());

    private Vector2i GetSelfPosition() {
        var (width, height) = AnchorOffset = ContentBounds.Anchor(Anchor);
        return new Vector2i((int)(X - width * ScaleX), (int)(Y - height * ScaleY));
    }

    // move tooltip mode out into client rather than built in feature
    private Vector2i GetPositionWithAnchor() => _isDragging && !_dragUpdatesPosition ? Stage.Mouse.GetMousePosition() - _dragOffset : GetSelfPosition();

    internal virtual void SetStageReference(Stage stage) => Stage = stage;

    /// <summary>
    /// In the coordinates of a container it's inside of, from the positions as they are now and not from the last update
    /// </summary>
    public Box2i GetBounds(DisplayObject container) {
        var bounds = ContentBounds;
        for (var obj = this; obj != null && obj != container; obj = obj.Parent) {
            bounds = Bounds.Scale(bounds, obj.Scale).Translate(obj.GetSelfPosition());
        }

        return new Box2i(bounds.MinX, bounds.MinY, bounds.MaxX, bounds.MaxY);
    }

    internal float StageAlpha => State.Alpha;

    internal bool IsShown => DisplayState.Visible;

    // Checked as it is now, CanInteract is from the last update
    internal bool AcceptsClicks {
        get {
            if (!Visible || !MouseEnabled) {
                return false;
            }

            for (var obj = Parent; obj != null; obj = obj.Parent) {
                var state = obj.GetDisplayState();
                if (!state.Visible || !state.MouseChildren) {
                    return false;
                }
            }

            return true;
        }
    }

    internal bool IsInside(DisplayObject container) {
        var obj = this;
        while (obj != null && obj != container) {
            obj = obj.Parent;
        }

        return obj != null;
    }

    // In tab order, children that are drawn later are on top
    internal virtual void CollectFocusTargets(List<DisplayObject> targets) {
        if (!Visible) {
            return;
        }

        if (IsModal) {
            targets.Clear();
        }

        if ((TabEnabled && MouseEnabled) || Stage?.Focus == this) { // the focus could have been disabled, it still moves on from there
            targets.Add(this);
        }
    }
    
    private protected virtual DisplayState GetDisplayState() => new(Visible, false);
    
    internal virtual bool Update(bool dirty, ObjectState state, DisplayState displayState) {
        UpdateState(dirty, state, displayState);

        if (!DisplayState.Visible) {
            return false;
        }

        var inBounds = IsSelfInBounds(Stage.Mouse.GetMousePosition());
        if (inBounds && CanInteract) {
            Stage.CurrentHighestSprite = this;
        }

        return inBounds;
    }

    private protected void UpdateState(bool dirty, ObjectState state, DisplayState displayState) {
        DirtyInstance = dirty || DirtyInstance;
        State = state + new ObjectState(GetSelfPosition(), Scale, Alpha, Rotation * MathHelper.DegToRad, Scissor);
        DisplayState = displayState + GetDisplayState();
        CanInteract = DisplayState.Visible && displayState.MouseChildren && MouseEnabled;

        if (ClampToStage) {
            State.Position = Vector2i.ClampMaxMin(State.Position, new Vector2i((int)(Stage.StageWidth - State.Scale.X * ContentSizeWidth), (int)(Stage.StageHeight - State.Scale.Y * ContentSizeHeight)), Vector2i.Zero);
        }

        if (_isDragging) {
            State.Position = Stage.Mouse.GetMousePosition() - (_dragOffset * State.Scale).AsInt();
            if (_dragUpdatesPosition) {
                var local = (State.Position - state.Position) / state.Scale + AnchorOffset * Scale;
                var position = new Vector2i((int)MathF.Round(local.X), (int)MathF.Round(local.Y));
                if (_hasDragBounds) {
                    position = Vector2i.Clamp(position, _dragBounds.Min, _dragBounds.Max);
                }

                X = position.X;
                Y = position.Y;
                State.Position = GetGlobalPosition(state, position);
            } else if (_hasDragBounds) {
                State.Position = Vector2i.Clamp(State.Position, GetGlobalPosition(state, _dragBounds.Min), GetGlobalPosition(state, _dragBounds.Max));
            }
        }
    }
    
    private Vector2i GetGlobalPosition(in ObjectState parent, Vector2i position) {
        var local = (position.ToVector2() - AnchorOffset * Scale).AsInt();
        return (local * parent.Scale).AsInt() + parent.Position;
    }

    internal virtual void Draw() { }

    public Vector2i GetRelativeMousePosition() {
        if (Stage is null) {
            Logger.LogWarning("DisplayObject not attached to stage, unable to return local mouse coordinates!");
            return Vector2i.MinValue;
        }
        
        return GetLocalPosition(Stage.Mouse.GetMousePosition());
    }
    
    public Vector2i LocalToGlobal(Vector2i position) => (position * State.Scale).AsInt() + State.Position;

    private Vector2i GetLocalPosition(Vector2i position) => ((position - State.Position) / State.Scale).AsInt();

    // finds the top object under the position, with the same rules Update uses for the mouse
    internal virtual bool HitTest(Vector2i position, bool canInteract, ref DisplayObject target) {
        if (!Visible || !IsSelfInBounds(position)) {
            return false;
        }

        if (canInteract && MouseEnabled) {
            target = this;
        }

        return true;
    }

    private protected bool IsSelfInBounds(Vector2i position) {
        if (!State.Scissor.Contains(position)) {
            return false;
        }

        if (!ContentBounds.HasArea) { // guard for the one pixel hole in empty bounds
            return false;
        }

        return IsInBounds(GetLocalPosition(position), HitboxType);
    }

    private bool IsInBounds(Vector2i position, CollisionType type) => type switch {
        CollisionType.Square => HitboxSquare(position),
        CollisionType.Ellipse => HitboxEllipse(position),
        CollisionType.Vertices => HitboxComplex(position),
        CollisionType.Custom => CustomHitbox(position),
        _ => throw new ArgumentOutOfRangeException($"{type} not handled in InternalBoundsCheck")
    };

    private protected virtual bool HitboxSquare(Vector2i position) => false;
    
    private protected virtual bool HitboxEllipse(Vector2i position) => false;
    
    private protected virtual bool HitboxComplex(Vector2i position) => false;

    /// <param name="pos">local mouse coords</param>
    protected virtual bool CustomHitbox(Vector2i pos) => throw new MissingMethodException("Sprite must define override for CustomHitbox");

    #region Events
    
    private static readonly HashSet<string> BroadcastEvents = [Event.EnterFrame];
    
    internal static readonly Dictionary<string, CachedList<DisplayObject>> BroadcastMap = new();

    public sealed override void AddEventListener<T>(EventType<T> type, Action callback, bool capture = false) {
        AddBroadcast(type, callback, capture);
        base.AddEventListener(type, callback, capture);
    }
    
    public sealed override void AddEventListener<T>(EventType<T> type, Action<Event> callback, bool capture = false) {
        AddBroadcast(type, callback, capture);
        base.AddEventListener(type, callback, capture);
    }

    public sealed override void AddEventListener<T>(EventType<T> type, Action<T> callback, bool capture = false) {
        AddBroadcast(type, callback, capture);
        base.AddEventListener(type, callback, capture);
    }

    public sealed override void RemoveEventListener<T>(EventType<T> type, Action callback, bool capture = false) {
        base.RemoveEventListener(type, callback, capture);
        RemoveBroadcast(type);
    }

    public sealed override void RemoveEventListener<T>(EventType<T> type, Action<Event> callback, bool capture = false) {
        base.RemoveEventListener(type, callback, capture);
        RemoveBroadcast(type);
    }

    public sealed override void RemoveEventListener<T>(EventType<T> type, Action<T> callback, bool capture = false) {
        base.RemoveEventListener(type, callback, capture);
        RemoveBroadcast(type);
    }

    private static bool IsBroadcast(string type) => BroadcastEvents.Contains(type);

    private void AddBroadcast(string type, Delegate callback, bool capture) {
        if (!IsBroadcast(type)) {
            return;
        }

        if (HasListener(type, callback, capture)) {
            throw new InvalidOperationException($"{callback.Method.Name} is already added to {type} on {GetType().Name}");
        }

        if (HasListener(type)) {
            return;
        }

        if (!BroadcastMap.TryGetValue(type, out var list)) {
            BroadcastMap[type] = list = [];
        }

        list.Add(this);
    }

    private void RemoveBroadcast(string type) {
        if (IsBroadcast(type) && !HasListener(type) && BroadcastMap.TryGetValue(type, out var list)) {
            list.Remove(this);
        }
    }
    
    public sealed override void DispatchEvent(Event @event) {
        if (@event is null || string.IsNullOrWhiteSpace(@event.Type)) {
            throw new Exception("Event or Event.Type must not be null, empty, or whitespace");
        }
        
        DispatchWithCapture(@event);
    }

    internal void DispatchInternal(Event @event) => base.DispatchEventInternal(@event);

    internal void DispatchWithCapture(Event @event) {
        if (@event.Target is null) {
            @event.SetTarget(this);
        }
        
        if (Parent != null) {
            var chain = AncestorPool.Pop();
        
            var obj = this;

            while ((obj = obj!.Parent) != null) {
                chain.Add(obj);
            }

            @event.Phase = EventPhase.Capture;
            for (var i = chain.Count - 1; i >= 0; i--) {
                if (@event.ImmediateStop) {
                    AncestorPool.Push(chain);
                    return;
                }
                chain[i].DispatchInternal(@event);
            }
            
            AncestorPool.Push(chain);

            if (@event.Stop) {
                return;
            }
        }

        @event.Phase = EventPhase.Target;
        DispatchEventInternal(@event);
    }

    internal sealed override void DispatchEventInternal(Event @event) {
        var parent = @event.Bubbles ? Parent : null;
        base.DispatchEventInternal(@event);
        
        if (@event.Stop || parent is null || parent == this) {
            return;
        }
        
        @event.Phase = EventPhase.Bubble;
        parent.DispatchEventInternal(@event);
    }
    
    internal virtual void DispatchChildren(Event @event) { }

    #endregion
}