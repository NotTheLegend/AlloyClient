using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using OpenTK.Platform;

namespace AlloyClient.Ui.Components.Elements;

public sealed class DropDownList : UiElement {

    private const int FontSize = 21;
    private const int OutlineSize = 1;
    private const int LabelGap = 7;
    private const int ArrowMargin = 16;
    private const int MaxRows = 10; // longer lists scroll
    private const uint TextColor = 0xB3B3B3;

    public static bool IsOpen { get; private set; }

    public int Index { get; private set; }
    public string Value => _options[Index];

    private readonly int _width;
    private readonly int _height;
    private readonly Option _selected;
    private readonly ScrollableContainerV _list;

    private string[] _options;

    public DropDownList(string[] options, int width, int height, string label = "") {
        _width = width;
        _height = height;
        _selected = AddChild(new Option(options[0], width, height));
        _selected.AddEventListener(MouseEvent.LeftClick, Open);
        _selected.AddChild(CreateArrow(height, 0));

        _list = new ScrollableContainerV(new ScrollableContainerConfig { Width = width });
        _list.IsModal = true;
        _list.AddEventListener(Event.Cancel, Close);
        _list.AddChild(CreateArrow(height, 90));

        if (label != "") {
            var labelText = AddChild(new SimpleText(new TextConfig {
                Text = $"{label}:", Y = TextY(height), FontSize = FontSize, FontType = FontType.Bold
            }));
            _selected.X = labelText.Width + LabelGap;
        }

        SetOptions(options, 0);
    }

    private static SimpleText CreateArrow(int height, float rotation) {
        var arrow = new SimpleText(new TextConfig {
            Text = ">", X = ArrowMargin, Y = height / 2, FontSize = FontSize, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle
        });
        arrow.Rotation = rotation;
        arrow.MouseEnabled = false;
        return arrow;
    }
    
    public void SetOptions(string[] options, int index) {
        _options = options;
        Index = index;
        _selected.SetText(Value);

        if (_list.Parent != null) {
            FillList();
        }
    }

    private void FillList() {
        var rowHeight = _height - OutlineSize;

        _list.Content.RemoveChildren();
        for (var i = 0; i < _options.Length; i++) {
            var value = _options[i];
            var option = _list.Content.AddChild(new Option(value, _width, _height));
            option.Y = i * rowHeight;
            option.AddEventListener(MouseEvent.LeftClick, () => {
                Close();
                SetValue(value); // not by index, the options can change right before the click
            });
        }

        _list.Resize(_width, Math.Min(_options.Length, MaxRows) * rowHeight + OutlineSize);
        PlaceList();
    }

    public void SetIndex(int index) {
        if (index == Index) {
            return;
        }

        Index = index;
        _selected.SetText(Value);
        DispatchEvent(new Event(Event.Changed));
    }

    public void SetValue(string value) {
        var index = Array.IndexOf(_options, value);
        if (index != -1) {
            SetIndex(index);
        }
    }
    
    private static int TextY(int height, float fontSize = FontSize) => (int)(height - fontSize) / 2;

    protected override void OnRemovedFromStage() => Close();

    protected override void OnResize(ResizeEvent args) => Close();

    private void Open(MouseEvent args) {
        args.StopImmediatePropagation();
        if (_list.Parent != null) {
            return;
        }

        FillList();
        if (_options.Length > MaxRows) {
            _list.SetPosition((Index - MaxRows / 2f) / (_options.Length - MaxRows)); // the selected one is in the middle
        }
        Stage.AddChild(_list);
        if (Stage.IsFocusVisible) {
            Stage.Focus = _list.Content.GetChildAt(Index);
        }

        IsOpen = true;
        AddEventListener(Event.EnterFrame, CloseWhenMouseLeaves);
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
    }

    private void PlaceList() {
        var position = LocalToGlobal(new Vector2i(_selected.X, 0));
        _list.Scale = Stage.ScreenScale;
        _list.X = position.X;
        _list.Y = Math.Max(0, Math.Min(position.Y, Stage.StageHeight - (int)(_list.ViewHeight * _list.ScaleY)));
    }

    private void Close() {
        if (_list.Parent == null) {
            return;
        }

        IsOpen = false;
        RemoveEventListener(Event.EnterFrame, CloseWhenMouseLeaves);
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        Stage.RemoveChild(_list);
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape) {
            args.StopImmediatePropagation();
            Close();
        }
    }

    private void CloseWhenMouseLeaves() {
        if (Stage.IsFocusVisible || Stage.Mouse.IsButtonDown(MouseButton.Button1)) { // could be dragging the scrollbar
            return;
        }

        var mouse = Stage.Mouse.GetMousePosition() - new Vector2i(_list.X, _list.Y);
        if (mouse.X < 0 || mouse.Y < 0 || mouse.X >= _list.ViewWidth * _list.ScaleX || mouse.Y >= _list.ViewHeight * _list.ScaleY) {
            Close();
        }
    }

    private sealed class Option : Sprite {

        private const uint BackgroundColor = 0x363636;
        private const uint BackgroundHoverColor = 0x565656;

        private readonly int _width;
        private readonly int _height;
        private readonly SimpleText _text;

        public Option(string text, int width, int height) {
            _width = width;
            _height = height;

            MouseChildren = false;
            TabEnabled = true;
            Graphics.SetOutline(OutlineSize, TextColor);
            DrawBackground(BackgroundColor);

            _text = AddChild(new SimpleText(new TextConfig {
                FontSize = FontSize, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = width, Layout = new TextLayout(TextAlign.Center, false)
            }));
            SetText(text);

            AddEventListener(MouseEvent.MouseOver, () => DrawBackground(BackgroundHoverColor));
            AddEventListener(MouseEvent.MouseOut, () => DrawBackground(BackgroundColor));
        }

        public void SetText(string text) {
            _text.SetText(text);
            _text.SetFontSize(FontSize);

            var room = _width - ArrowMargin * 4;
            var fontSize = Math.Min(FontSize, FontSize * room / _text.TextWidth);
            _text.SetFontSize(fontSize);
            _text.Y = TextY(_height, fontSize);
        }

        private void DrawBackground(uint color) {
            var g = Graphics;
            g.Clear();
            g.BeginFill(color);
            g.DrawRect(0, 0, _width, _height);
            g.EndFill();
        }
    }
}
