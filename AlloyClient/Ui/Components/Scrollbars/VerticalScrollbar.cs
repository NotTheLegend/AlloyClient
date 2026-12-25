using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;

namespace AlloyClient.Ui.Components.Scrollbars;

public class VerticalScrollbar : UiElement {

    private const int HeightOffset = 0;

    public float Position => _indicator.Height == _background.Height ? 0 : (_indicator.Y - _background.Y) / (_background.Height - _indicator.Height * 1f);

    private int _width;
    private int _height;

    private readonly bool _horizontalScroll;

    private readonly NineSliceRect _background;
    private readonly NineSliceRect _indicator;
    private readonly Sprite _upArrow;
    private readonly Sprite _downArrow;

    private float _jumpDistance = 0f;
    private float _speed = 1f;
    private float _change = 0f;
    private double _lastUpdateTime = 0f;
    
    public VerticalScrollbar(int width, int height, bool horizontalScroll = false) {
        _horizontalScroll = horizontalScroll;

        _background = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBar, CutX = 4, CutY = 4, Width = width, Height = height, MouseEnabled = true
        });
        _background.Y = HeightOffset;
        _background.SetColor(Color.Black);
        _background.AddEventListener(MouseEvent.LeftDown, OnBackgroundDown);
        AddChild(_background);
        
        _indicator = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBar, CutX = 4, CutY = 4, Width = width, Height = height, MouseEnabled = true
        });
        _indicator.Y = HeightOffset;
        _indicator.AddEventListener(MouseEvent.MouseOver, OnIndicatorOver);
        _indicator.AddEventListener(MouseEvent.MouseOut, OnIndicatorOut);
        _indicator.AddEventListener(MouseEvent.LeftDown, OnIndicatorDragStart);
        AddChild(_indicator);

        _upArrow = new Sprite();
        _upArrow.AddEventListener(MouseEvent.MouseOver, OnIndicatorOver);
        _upArrow.AddEventListener(MouseEvent.MouseOut, OnIndicatorOut);
        _upArrow.AddEventListener(MouseEvent.LeftDown, OnUpArrowDown);
        AddChild(_upArrow);

        _downArrow = new Sprite();
        _downArrow.AddEventListener(MouseEvent.MouseOver, OnIndicatorOver);
        _downArrow.AddEventListener(MouseEvent.MouseOut, OnIndicatorOut);
        _downArrow.AddEventListener(MouseEvent.LeftDown, OnDownArrowDown);
        AddChild(_downArrow);
        
        Resize(width, height);
    }

    protected override void OnAddedToStage() {
        Parent.AddEventListener(MouseEvent.ScrollVertical, OnMouseWheel);
        if (_horizontalScroll) {
            Parent.AddEventListener(MouseEvent.ScrollHorizontal, OnHorizontalWheel);
        }
    }

    protected override void OnRemovedFromStage() {
        Parent.RemoveEventListener(MouseEvent.ScrollVertical, OnMouseWheel);
        Parent.RemoveEventListener(MouseEvent.ScrollHorizontal, OnHorizontalWheel);
        OnArrowUp();
        OnIndicatorDragStop();
    }

    public void SetIndicatorSize(int scissorHeight, int totalHeight, bool zeroPos = true) {
        var height = totalHeight == 0 ? _background.Height : (int)(1f * scissorHeight / totalHeight * _background.Height);
        height = Math.Min(_background.Height, Math.Max(_width, height));
        _indicator.Resize(_width, height);
        _jumpDistance = 1f * scissorHeight / (totalHeight - scissorHeight);

        if (zeroPos) {
            SetPosition(0f);
        }
    }

    public void Resize(int width, int height) {
        _width = width;
        _height = height;
        var arrowHeight = (int)(width * 0.75f);

        const int gap = 2;
        
        _background.Resize(width, height - arrowHeight * 2 - gap * 2);
        _indicator.Resize(width, height - arrowHeight * 2 - gap * 2);
        _background.Y = arrowHeight + gap;
        _indicator.Y = arrowHeight + gap;
        
        DrawArrow(width, arrowHeight, true, _upArrow.Graphics);
        DrawArrow(width, arrowHeight, false, _downArrow.Graphics);
        _downArrow.Y = height - arrowHeight;
        SetPosition(0f);
    }

    private void SendPosition() => DispatchEvent(new Event(Event.Changed));

    public void SetPosition(float height) {
        height = Math.Max(0, Math.Min(1, height));
        _indicator.Y = (int)(height * (_background.Height - _indicator.Height) + _background.Y);
        SendPosition();
    }

    public void JumpPosition(float mult) => SetPosition(Position + (_jumpDistance * mult));

    private void OnBackgroundDown() {
        var direction = GetRelativeMousePosition().Y < _indicator.Y;
        JumpPosition(direction ? -1 : 1);
    }

    private void OnMouseWheel(MouseEvent args) {
        switch (args.VerticalDelta) {
            case >0:
                JumpPosition(-0.2f);
                break;
            case <0:
                JumpPosition(0.2f);
                break;
        }
    }

    private void OnHorizontalWheel(MouseEvent args) => JumpPosition(0.2f * Math.Sign(args.HorizontalDelta));

    private void OnIndicatorOver(MouseEvent args) => (args.CurrentTarget as Sprite)?.ColorTransformation = Transforms.WhiteHover;
    
    private void OnIndicatorOut(MouseEvent args) => (args.CurrentTarget as Sprite)?.ColorTransformation = Transforms.Default;

    private void OnIndicatorDragStart() {
        Stage.AddEventListener(MouseEvent.LeftUp, OnIndicatorDragStop);
        Stage.AddEventListener(MouseEvent.MouseMove, OnIndicatorDragMove);
        _indicator.StartDrag(new Box2i(0, _background.Y, 0, _background.Height - _indicator.Height + _background.Y));
        SendPosition();
    }
    
    private void OnIndicatorDragMove() => SendPosition();

    private void OnIndicatorDragStop() {
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnIndicatorDragStop);
        Stage.RemoveEventListener(MouseEvent.MouseMove, OnIndicatorDragMove);
        _indicator.StopDrag();
        SendPosition();
    }

    private void OnUpArrowDown() {
        AddEventListener(Event.EnterFrame, OnArrowFrameEnter);
        Stage.AddEventListener(MouseEvent.LeftUp, OnArrowUp);
        _change = -_speed;
        _lastUpdateTime = Stage.GameTime.TotalMs;
    }

    private void OnDownArrowDown() {
        AddEventListener(Event.EnterFrame, OnArrowFrameEnter);
        Stage.AddEventListener(MouseEvent.LeftUp, OnArrowUp);
        _change = _speed;
        _lastUpdateTime = Stage.GameTime.TotalMs;
    }

    private void OnArrowUp() {
        RemoveEventListener(Event.EnterFrame, OnArrowFrameEnter);
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnArrowUp);
    }

    private void OnArrowFrameEnter() {
        var time = Stage.GameTime.TotalMs;
        var dt = (time - _lastUpdateTime) / 1000d;
        var dist = (_height - _width * 3) * dt * _change;
        SetPosition((float)((_indicator.Y + dist - _background.Y) / (_background.Height - _indicator.Height)));
        _lastUpdateTime = time;
    }
    
    private static void DrawArrow(int w, int h, bool up, VectorGraphics g) {
        var tip = up ? 0 : h;
        var side = h - tip;
        g.Clear();
        g.BeginFill((uint)3487029, 0.01f);
        g.DrawRect(0, 0, w, h);
        g.EndFill();
        g.BeginFill(16777215, 1);
        g.MoveTo(0, side);
        g.LineTo(w / 2f, tip);
        g.LineTo(w, side);
        g.LineTo(0, side);
        g.EndFill();
    }
}