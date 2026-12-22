using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;

namespace AlloyClient.Ui.Components.Scrollbars;

public class HorizontalScrollbar : UiElement {

    private const int Gap = 2;
    private const double Speed = 0.001;

    public float Position => _indicator.Width == _background.Width ? 0 : (_indicator.X - _background.X) / (_background.Width - _indicator.Width * 1f);

    private int _height;

    private readonly bool _verticalScroll;

    private readonly NineSliceRect _background;
    private readonly NineSliceRect _indicator;
    private readonly Sprite _leftArrow;
    private readonly Sprite _rightArrow;

    private float _jumpDistance;
    private int _direction;
    private float _arrowPosition;

    /// <param name="verticalScroll">Also move with the vertical scroll wheel</param>
    public HorizontalScrollbar(int width, int height, bool verticalScroll = false) {
        _verticalScroll = verticalScroll;

        _background = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBar, CutX = 4, CutY = 4, Width = width, Height = height, MouseEnabled = true
        });
        _background.SetColor(Color.Black);
        _background.AddEventListener(MouseEvent.LeftDown, OnBackgroundDown);
        AddChild(_background);

        _indicator = new NineSliceRect(new NineSliceConfig {
            SliceData = SliceLibrary.ScrollBar, CutX = 4, CutY = 4, Width = width, Height = height, MouseEnabled = true
        });
        AddHover(_indicator);
        _indicator.AddEventListener(MouseEvent.LeftDown, OnIndicatorDragStart);
        AddChild(_indicator);

        _leftArrow = AddArrow(-1);
        _rightArrow = AddArrow(1);

        Resize(width, height);
    }

    protected override void OnAddedToStage() {
        Parent.AddEventListener(MouseEvent.ScrollHorizontal, OnHorizontalWheel);
        if (_verticalScroll) {
            Parent.AddEventListener(MouseEvent.ScrollVertical, OnVerticalWheel);
        }
    }

    protected override void OnRemovedFromStage() {
        Parent.RemoveEventListener(MouseEvent.ScrollHorizontal, OnHorizontalWheel);
        Parent.RemoveEventListener(MouseEvent.ScrollVertical, OnVerticalWheel);
        OnArrowUp();
        OnIndicatorDragStop();
    }

    public void SetIndicatorSize(int scissorWidth, int totalWidth, bool zeroPos = true) {
        var width = totalWidth == 0 ? _background.Width : (int)(1f * scissorWidth / totalWidth * _background.Width);
        width = Math.Min(_background.Width, Math.Max(_height, width));
        _indicator.Resize(width, _height);
        _jumpDistance = 1f * scissorWidth / (totalWidth - scissorWidth);

        if (zeroPos) {
            SetPosition(0f);
        }
    }

    public void Resize(int width, int height) {
        _height = height;
        var arrowWidth = (int)(height * 0.75f);
        var trackWidth = width - (arrowWidth + Gap) * 2;

        _background.Resize(trackWidth, height);
        _indicator.Resize(trackWidth, height);
        _background.X = arrowWidth + Gap;

        DrawArrow(arrowWidth, height, true, _leftArrow.Graphics);
        DrawArrow(arrowWidth, height, false, _rightArrow.Graphics);
        _rightArrow.X = width - arrowWidth;
        SetPosition(0f);
    }

    public void SetPosition(float position) {
        position = Math.Clamp(position, 0f, 1f);
        _indicator.X = (int)(position * (_background.Width - _indicator.Width) + _background.X);
        SendPosition();
    }

    public void JumpPosition(float mult) => SetPosition(Position + _jumpDistance * mult);

    private void SendPosition() => DispatchEvent(new Event(Event.Changed));

    private void OnVerticalWheel(MouseEvent args) => JumpPosition(-0.2f * args.VerticalDelta);

    private void OnHorizontalWheel(MouseEvent args) => JumpPosition(0.2f * args.HorizontalDelta);

    private void OnBackgroundDown() => JumpPosition(GetRelativeMousePosition().X < _indicator.X ? -1 : 1);

    private void OnIndicatorDragStart() {
        Stage.AddEventListener(MouseEvent.LeftUp, OnIndicatorDragStop);
        Stage.AddEventListener(MouseEvent.MouseMove, SendPosition);
        _indicator.StartDrag(new Box2i(_background.X, 0, _background.Width - _indicator.Width + _background.X, 0));
    }

    private void OnIndicatorDragStop() {
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnIndicatorDragStop);
        Stage.RemoveEventListener(MouseEvent.MouseMove, SendPosition);
        _indicator.StopDrag();
    }

    private Sprite AddArrow(int direction) {
        var arrow = new Sprite();
        AddHover(arrow);
        arrow.AddEventListener(MouseEvent.LeftDown, () => {
            _direction = direction;
            _arrowPosition = Position;
            AddEventListener(Event.EnterFrame, OnArrowFrameEnter);
            Stage.AddEventListener(MouseEvent.LeftUp, OnArrowUp);
        });
        return AddChild(arrow);
    }

    private void OnArrowUp() {
        RemoveEventListener(Event.EnterFrame, OnArrowFrameEnter);
        Stage.RemoveEventListener(MouseEvent.LeftUp, OnArrowUp);
    }

    private void OnArrowFrameEnter() {
        _arrowPosition = Math.Clamp(_arrowPosition + (float)(Stage.GameTime.ElapsedMs * Speed * _direction), 0f, 1f);
        SetPosition(_arrowPosition);
    }

    private static void AddHover(Sprite sprite) {
        sprite.AddEventListener(MouseEvent.MouseOver, () => sprite.ColorTransformation = Transforms.WhiteHover);
        sprite.AddEventListener(MouseEvent.MouseOut, () => sprite.ColorTransformation = Transforms.Default);
    }

    private static void DrawArrow(int w, int h, bool left, VectorGraphics g) {
        var tip = left ? 0 : w;
        var side = w - tip;
        g.Clear();
        g.BeginFill(0x353535, 0.01f);
        g.DrawRect(0, 0, w, h);
        g.EndFill();
        g.BeginFill(0xFFFFFF);
        g.MoveTo(side, 0);
        g.LineTo(tip, h / 2f);
        g.LineTo(side, h);
        g.EndFill();
    }
}