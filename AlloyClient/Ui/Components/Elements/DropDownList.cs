using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class DropDownList : UiElement {

    private const int FontSize = 21;
    private const int OutlineSize = 1;
    private const int LabelGap = 7;
    private const int ArrowMargin = 16;
    private const uint TextColor = 0xB3B3B3;

    public int Index { get; private set; }
    public string Value => _options[Index];

    private readonly string[] _options;
    private readonly Option _selected;
    private readonly Container _list = new();

    public DropDownList(string[] options, int width, int height, string label = "") {
        _options = options;
        _selected = AddChild(new Option(Value, width, height));
        _selected.AddEventListener(MouseEvent.LeftClick, Open);
        _selected.AddChild(CreateArrow(height, 0));

        if (label != "") {
            var labelText = AddChild(new SimpleText(new TextConfig {
                Text = $"{label}:", Y = TextY(height), FontSize = FontSize, FontType = FontType.Bold
            }));
            _selected.X = labelText.Width + LabelGap;
        }

        for (var i = 0; i < options.Length; i++) {
            var index = i;
            var option = _list.AddChild(new Option(options[i], width, height));
            option.Y = i * (height - OutlineSize);
            option.AddEventListener(MouseEvent.LeftClick, () => {
                Close();
                SetIndex(index);
            });
        }

        _list.AddChild(CreateArrow(height, 90));
    }

    private static SimpleText CreateArrow(int height, float rotation) {
        var arrow = new SimpleText(new TextConfig {
            Text = ">", X = ArrowMargin, Y = height / 2, FontSize = FontSize, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle
        });
        arrow.Rotation = rotation;
        arrow.MouseEnabled = false;
        return arrow;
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
    
    private static int TextY(int height) => (height - FontSize) / 2;

    protected override void OnRemovedFromStage() => Close();

    protected override void OnResize(ResizeEvent args) => Close();

    private void Open(MouseEvent args) {
        args.StopImmediatePropagation();
        if (_list.Parent != null) {
            return;
        }

        var position = LocalToGlobal(new Vector2i(_selected.X, 0));
        _list.Scale = Stage.ScreenScale;
        _list.X = position.X;
        _list.Y = Math.Max(0, Math.Min(position.Y, Stage.StageHeight - _list.Height));
        Stage.AddChild(_list);
        AddEventListener(Event.EnterFrame, CloseWhenMouseLeaves);
    }

    private void Close() {
        if (_list.Parent == null) {
            return;
        }

        RemoveEventListener(Event.EnterFrame, CloseWhenMouseLeaves);
        Stage.RemoveChild(_list);
    }

    private void CloseWhenMouseLeaves() {
        var mouse = Stage.Mouse.GetMousePosition() - new Vector2i(_list.X, _list.Y);
        if (mouse.X < 0 || mouse.Y < 0 || mouse.X >= _list.Width || mouse.Y >= _list.Height) {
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
            Graphics.SetOutline(OutlineSize, TextColor);
            DrawBackground(BackgroundColor);

            _text = AddChild(new SimpleText(new TextConfig {
                Text = text, Y = TextY(height), FontSize = FontSize, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = width, Layout = new TextLayout(TextAlign.Center, false)
            }));

            AddEventListener(MouseEvent.MouseOver, () => DrawBackground(BackgroundHoverColor));
            AddEventListener(MouseEvent.MouseOut, () => DrawBackground(BackgroundColor));
        }

        public void SetText(string text) => _text.SetText(text);

        private void DrawBackground(uint color) {
            var g = Graphics;
            g.Clear();
            g.BeginFill(color);
            g.DrawRect(0, 0, _width, _height);
            g.EndFill();
        }
    }
}
