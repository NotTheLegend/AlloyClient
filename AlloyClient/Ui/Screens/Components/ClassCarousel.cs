// <claude-generated/>
using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Assets.Libraries;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Scrollbars;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

/// <summary>
/// Ring of all classes with the selected one in front, turned by the scrollbar, the mouse wheel, dragging or flinging it, or clicking a class.
/// Dispatches <see cref="Event.Changed"/> when another class arrives in front, not for the ones it passes on the way
/// </summary>
public sealed class ClassCarousel : UiContainer {

    public const int CarouselHeight = 130;

    private const int Radius = 316;
    private const float AngleStep = MathF.PI / 9; // shows 4 classes on each side
    private const int RingY = 60;
    private const int ScrollbarHeight = 10;
    private const int ScrollbarMargin = 4;
    private const int DragStart = 4; // the mouse has to move this far, or it's a click
    private const float TurnStrength = 11; // higher is faster
    private const float MaxDistance = 2.5f; // limits the speed of big jumps
    private const int MaxAhead = 4; // classes left to turn, more scrolling than this is ignored
    private const float FlingStrength = 6; // lower turns further and longer
    private const float MaxFlingSpeed = 30; // about 10 classes far
    private const float CatchSpeed = 1; // pressing the ring stops it when it's faster than this, when it's slower it can be a click
    private const float SpeedTime = 0.04f; // seconds the drag's speed is averaged over, the mouse doesn't move every frame

    public ushort SelectedType { get; private set; }

    private readonly Container _ring = new(new ContainerConfig { Y = RingY });
    private readonly LoopScrollbar _scrollbar;
    private readonly List<ClassRect> _classes = [];
    private float _position; // class in front, between two of them while turning
    private float _speed; // classes per second
    private int _target; // not wrapped, so it always turns the short way
    private float _scroll; // touchpads send less than a whole step

    private bool _mouseDown;
    private bool _dragged; // or caught while turning, both aren't clicks
    private int _dragX;
    private float _dragPosition;
    private float _dragSpeed; // classes per pixel
    private float _lastPosition;
    private bool _canFling;
    private bool _flinging;

    public ClassCarousel(int width, ushort selectedType) {
        SelectedType = selectedType;
        var background = AddChild(new CutEdgeRect(new CutEdgeConfig {
            Width = width, Height = CarouselHeight, CutX = NewCharacterScreen.BoxCut, CutY = NewCharacterScreen.BoxCut, Cuts = CutEdges.Top, Color = Color.RGB(NewCharacterScreen.BoxColor), MouseEnabled = true
        }));

        _ring.X = width / 2;
        AddChild(_ring);

        foreach (var type in ObjectLibrary.TypeToClassProps.Keys.Order()) {
            var rect = new ClassRect(type);
            var index = _classes.Count;
            rect.AddEventListener(MouseEvent.LeftClick, () => {
                if (!_dragged) {
                    TurnTo(index);
                }
            });
            _classes.Add(_ring.AddChild(rect));

            if (type == selectedType) {
                _position = _target = index;
            }
        }

        _scrollbar = AddChild(new LoopScrollbar(width - ScrollbarMargin * 2, ScrollbarHeight, _classes.Count));
        _scrollbar.X = ScrollbarMargin;
        _scrollbar.Y = CarouselHeight - ScrollbarMargin - ScrollbarHeight;
        _scrollbar.Track.AddEventListener(MouseEvent.LeftDown, () => TurnTo(_scrollbar.MouseSlot));
        _scrollbar.Handle.AddEventListener(MouseEvent.LeftDown, () => OnMouseDown(1 / _scrollbar.SlotWidth, false));

        const float ringSpeed = -1 / (Radius * AngleStep); // the front moves as fast as the mouse
        _ring.AddEventListener(MouseEvent.LeftDown, () => OnMouseDown(ringSpeed, true));
        background.AddEventListener(MouseEvent.LeftDown, () => OnMouseDown(ringSpeed, true));
        Layout();

        AddEventListener(MouseEvent.ScrollVertical, args => Scroll(-args.VerticalDelta));
        AddEventListener(MouseEvent.ScrollHorizontal, args => Scroll(args.HorizontalDelta));
    }

    private void OnMouseDown(float dragSpeed, bool canFling) {
        _mouseDown = true;
        _dragged = MathF.Abs(_speed) > CatchSpeed;
        _dragX = GetRelativeMousePosition().X;
        _dragPosition = _lastPosition = _position;
        _dragSpeed = dragSpeed;
        _canFling = canFling;
        _flinging = false;
        _speed = 0;
        Stage.AddEventListener(MouseEvent.MouseMove, OnDrag);
        Stage.AddEventListener(MouseEvent.LeftUp, OnMouseUp);
    }

    private void OnDrag() {
        var distance = GetRelativeMousePosition().X - _dragX;
        if (_dragged || Math.Abs(distance) >= DragStart) {
            _dragged = true;
            _position = _dragPosition + distance * _dragSpeed;
            Layout();
        }
    }

    private void OnMouseUp() {
        StopDrag();
        _speed = _canFling ? Math.Clamp(_speed, -MaxFlingSpeed, MaxFlingSpeed) : 0;

        var front = (int)MathF.Round(_position);
        _target = (int)MathF.Round(_position + _speed * 2 / FlingStrength); // from here the spring starts at the drag's speed and only gets slower
        _flinging = _target != front;
        if (!_flinging) {
            Select(_classes[Wrap(front)].Type);
        }
    }

    private void StopDrag() {
        _mouseDown = false;
        Stage.RemoveEventListener(MouseEvent.MouseMove, OnDrag);
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnMouseUp);
    }

    private void Scroll(float delta) {
        _scroll += delta;
        var classes = (int)_scroll;
        _scroll -= classes;
        Turn(classes);
    }

    private void TurnTo(int index) {
        var front = (int)MathF.Round(_position);
        var half = _classes.Count / 2;
        _target = front + Wrap(index - front + half) - half;
        _flinging = false;
    }

    private void Turn(int classes) {
        var front = (int)MathF.Round(_position);
        _target = Math.Clamp(_target + classes, front - MaxAhead, front + MaxAhead);
        _flinging = false;
    }

    private int Wrap(int index) => (index % _classes.Count + _classes.Count) % _classes.Count;

    protected override void OnAddedToStage() => AddEventListener(Event.EnterFrame, OnFrameEnter);

    protected override void OnRemovedFromStage() {
        RemoveEventListener(Event.EnterFrame, OnFrameEnter);
        StopDrag();
    }

    private void OnFrameEnter() {
        var time = (float)Stage.GameTime.ElapsedMs / 1000;
        if (_mouseDown) {
            _speed = MathHelper.Lerp((_position - _lastPosition) / time, _speed, MathF.Exp(-time / SpeedTime));
            _lastPosition = _position;
            return;
        }

        if (_position == _target) {
            return;
        }

        // damped spring: speeds up and slows down smoothly, and keeps its speed when the target changes
        var strength = _flinging ? FlingStrength : TurnStrength;
        var maxDistance = _flinging ? float.MaxValue : MaxDistance;
        var distance = Math.Clamp(_position - _target, -maxDistance, maxDistance);
        var step = (_speed + strength * distance) * time;
        var decay = MathF.Exp(-strength * time);
        _position += (distance + step) * decay - distance;
        _speed = (_speed - strength * step) * decay;

        var left = MathF.Abs(_target - _position);
        if (left < 0.005f && MathF.Abs(_speed) < 0.05f) {
            _position = _target;
            _speed = 0;
        }

        Layout();

        if (left < 0.5f) {
            Select(_classes[Wrap(_target)].Type);
        }
    }

    private void Select(ushort type) {
        if (type == SelectedType) {
            return;
        }

        SelectedType = type;
        DispatchEvent(new Event(Event.Changed));
    }

    private void Layout() {
        _scrollbar.SetPosition(_position);

        for (var i = 0; i < _classes.Count; i++) {
            var distance = MathF.IEEERemainder(i - _position, _classes.Count);
            var angle = distance * AngleStep; // the classes that don't fit are behind
            _classes[i].X = (int)MathF.Round(MathF.Sin(angle) * Radius);
            _classes[i].SetDepth(MathF.Abs(angle) < MathF.PI / 2 ? MathF.Cos(angle) : 0, MathF.Abs(distance));
        }

        var index = 0;
        foreach (var rect in _classes.OrderBy(rect => rect.Depth)) {
            _ring.SetChildIndex(rect, index++);
        }
    }

    private class ClassRect : ObjectRect {

        private const int Size = 120;
        private const float BackScale = 0.5f;
        private const float SideLight = 0.65f; // the class in front has 1
        private const float MinLight = 0.2f;
        private const float HoverLight = 1.3f;

        public readonly ushort Type;

        public float Depth { get; private set; } // 1 is the front, 0 is behind

        private float _light;
        private bool _over;

        public ClassRect(ushort type) : base(new ObjectRectConfig {
            Texture = TextureHelper.Create(ObjectLibrary.TypeToTextureData[type].AnimatedTextures.FaceDown[0], TextureType.GameAtlas),
            Width = Size,
            Height = Size,
            Anchor = UiAnchor.Middle,
            MouseEnabled = true,
        }) {
            Type = type;
            AddEventListener(MouseEvent.MouseOver, () => SetOver(true));
            AddEventListener(MouseEvent.MouseOut, () => SetOver(false));
        }

        /// <param name="distance">Classes away from the front</param>
        public void SetDepth(float depth, float distance) {
            Depth = depth;
            Visible = depth > 0.1f;
            Scale = new Vector2(MathHelper.Lerp(BackScale, 1f, depth));
            _light = MathHelper.Lerp(1f, Math.Max(SideLight * depth, MinLight), Math.Min(distance, 1f));
            UpdateColor();
        }

        private void SetOver(bool over) {
            _over = over;
            UpdateColor();
        }

        private void UpdateColor() {
            var light = _over ? MathHelper.Lerp(_light, HoverLight, 0.5f) : _light; // the darker it is, the more it lights up
            Alpha = _over ? 1f : Depth * 2;
            ColorTransformation = new ColorTransform(light, light, light, 1f);
        }
    }
}