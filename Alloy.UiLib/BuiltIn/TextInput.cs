using System;
using System.Text;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
using Alloy.UiLib.Rendering;
using OpenTK.Mathematics;
using OpenTK.Platform;

namespace Alloy.UiLib.BuiltIn;

public struct InputConfig {
    public int X = 0;
    public int Y = 0;
    public float FontSize = 10;
    public FontType FontType = FontType.Normal;
    public string Font = null;
    public Color Color = Color.White;
    public OutlineStyle OutlineStyle = new(Color.Black, 0);
    public GlowStyle GlowStyle = new(Color.Black, 4);
    public int Width = 100;
    public string DefaultText = "";
    public byte MaxCharacters = byte.MaxValue;
    public bool Password = false;
    public bool ClickToActivate = true;
    public Action OnFocus = null;
    public Action OnUnfocus = null;
    public UiAnchor Anchor = UiAnchor.None;
    
    public Action OnChange = null;
    
    public InputConfig() { }
}

public sealed class TextInput : CompositeShape, ITextInput {

    public const string BoxLookup = "textBox";

    private const int CutX = 2;
    private const int CutY = 2;

    public bool IsFocused => Stage?.Focus == this;
    public string Text => _inputText.ToString();
    private readonly StringBuilder _inputText = new();
    private bool _isDefaultText = true;
    
    private readonly float _fontScale;
    private readonly FontData _font;
    private TextEffects _effects;
    private Color _color;
    private readonly int _width;
    private readonly string _defaultText;
    private readonly byte _maxCharacters;
    private readonly bool _password;
    private readonly bool _clickActivate;
    private readonly Action _onFocus;
    private readonly Action _onUnfocus;

    private readonly NineSliceRect _textBox;
    private readonly SimpleText _caret;
    private int _caretIndex;
    private bool _isCaretActive = false;
    private double _lastCaretUpdateTime;
    private int _startIndex;
    private readonly float[] _caretStops;
    private int _caretStopCount;

    private const double DragScrollDelay = 33; // ms per character while dragging at the edge of the box
    private const double DragScrollStart = 250; // ms the mouse has to be held first, so a click there doesn't scroll

    private readonly ColorRect _selection;
    private int _selectionAnchor; // selection goes from here to the caret, same as the caret = nothing selected
    private bool _isSelecting; // mouse is held
    private double _nextDragScrollTime;

    private bool HasSelection => _selectionAnchor != _caretIndex;
    private int SelectionStart => Math.Min(_selectionAnchor, _caretIndex);
    private int SelectionEnd => Math.Max(_selectionAnchor, _caretIndex);

    private readonly int _maxVertexCount;
    private int _vertexCount;

    public TextInput(InputConfig config) {
        if (config.DefaultText.Length > config.MaxCharacters) {
            throw new ArgumentException($"DefaultText is {config.DefaultText.Length} characters but MaxCharacters is {config.MaxCharacters}", nameof(config));
        }

        X = config.X;
        Y = config.Y;
        _fontScale = config.FontSize;
        _font = UiRender.GetFont(config.Font, config.FontType);
        _effects = new TextEffects(config.OutlineStyle, config.GlowStyle);
        _width = config.Width;
        _defaultText = config.DefaultText;
        _maxCharacters = config.MaxCharacters;
        _password = config.Password;
        _clickActivate = config.ClickToActivate;
        _onFocus = config.OnFocus;
        _onUnfocus = config.OnUnfocus;
        Anchor = config.Anchor;

        MouseEnabled = true;
        TabEnabled = _clickActivate;
        FocusRect = false; // it has the caret

        TextureId = TextureType.Text;

        _inputText.Append(config.DefaultText);
        
        var selectionConfig = new ColorRectConfig { Y = CutY, Color = Color.RGB(0x3399FF), Alpha = 0.4f, MouseEnabled = false };
        _selection = new ColorRect(selectionConfig);
        AddChild(_selection);

        var caretConfig = new TextConfig { Text = "|", FontSize = config.FontSize, FontType = config.FontType, Font = config.Font, Color = config.Color, OutlineStyle = config.OutlineStyle, GlowStyle = config.GlowStyle };
        _caret = new SimpleText(caretConfig);
        _caret.Visible = false;
        _caret.ScaleX = 0.6f;
        AddChild(_caret);
        
        var rectConfig = new NineSliceConfig { Width = _width, Height = (int)(_font.LineHeight * _fontScale) + CutY * 3, SliceData = BoxLookup, CutX = CutX, CutY = CutY};
        _textBox = new NineSliceRect(rectConfig);
        AddChild(_textBox);
        
        HitboxType = CollisionType.Custom;
        
        AddEventListener(MouseEvent.LeftDown, OnMouseDown);
        AddEventListener(FocusEvent.FocusIn, OnFocusIn);
        AddEventListener(FocusEvent.FocusOut, OnFocusOut);
        AddEventListener(FocusEvent.FocusMove, OnFocusMove);

        _maxVertexCount = (_maxCharacters + 1) * 6;
        _caretStops = new float[_maxCharacters + 1]; // one per character plus the end of text
        
        _color = config.Color;
        ApplyEffects();
        
        FillData();
    }

    public void SetColor(Color color) {
        if (color == _color) {
            return;
        }

        _color = color;
        _caret.SetColor(color);
        ApplyEffects();
    }
    
    public void OutlineStyle(OutlineStyle style) {
        if (style == _effects.Outline) {
            return;
        }

        _effects.Outline = style;
        _caret.OutlineStyle(style);
        ApplyEffects();
    }
    
    public void GlowStyle(GlowStyle style) {
        if (style == _effects.Glow) {
            return;
        }

        _effects.Glow = style;
        _caret.GlowStyle(style);
        ApplyEffects();
    }
    
    private void ApplyEffects() {
        EnsureBufferLength(_maxVertexCount);
        ApplyEffects(GetGraphicsBuffer());
        EnsureBufferLength(_vertexCount);
    }

    private void ApplyEffects(Span<VertexUi> data) {
        var extra = _effects.Pack(_font, _fontScale);

        foreach (ref var vertex in data) {
            vertex.ColorChannel1 = _color;
            vertex.ColorChannel2 = _effects.Outline.Color;
            vertex.ColorChannel3 = _effects.Glow.Color;
            vertex.Extra = extra;
        }
    }
    
    private void OnFrameEnter() {
        if (!_isCaretActive) return;
        if (_isSelecting) {
            UpdateMouseSelection();
        }

        var gameTime = Stage.GameTime;
        if (gameTime.TotalMs - _lastCaretUpdateTime < 500) return;

        _lastCaretUpdateTime = gameTime.TotalMs;
        _caret.Visible = !_caret.Visible;
    }

    private void ResetCaretBlink() {
        _caret.Visible = true;
        _lastCaretUpdateTime = Stage.GameTime.TotalMs;
    }

    private void FillData() {
        using var _ = AlloyTrace.Measure(UiLibEvents.BuildText);
        var data = GetGraphicsBuffer(_maxVertexCount);
        var startX = CutX * 3;
        var startY = _font.Ascender * _fontScale + CutY * 3;
        var zero = new Vector2(startX, startY);

        var (start, end) = GetVisibleRange(_width - startX * 2 - _caret.Width);
        _startIndex = start;
        _caretStopCount = end - start + 1;

        var charCount = 1;
        
        var idx = 1;
        var len = _inputText.Length;
        var caretX = -1f;

        var password = _password && !_isDefaultText;

        for (var i = start; i < end; i++) {
            _caretStops[i - start] = zero.X;

            if (i == _caretIndex) {
                caretX = zero.X + 1;
            }

            var c = password ? '*' : _inputText[i];
            switch (c) {
                case '\n':
                case '\r': 
                    continue;
                default:
                    if (!_font.Glyphs.TryGetValue(c, out var glyph)) continue;

                    var uv = glyph.UV;
                    var q = _font.GetQuad(glyph, zero, _fontScale);
                    
                    float texIndex = _font.IndexOf(glyph);
                    
                    data[idx * 6 + 0].SetPositionUv(q.TopLeft, new Vector3(uv.TopLeft, texIndex)); //tl
                    data[idx * 6 + 1].SetPositionUv(q.TopRight, new Vector3(uv.TopRight, texIndex)); //tr
                    data[idx * 6 + 2].SetPositionUv(q.BottomRight, new Vector3(uv.BottomRight, texIndex)); //br
                    data[idx * 6 + 3].SetPositionUv(q.TopLeft, new Vector3(uv.TopLeft, texIndex)); //tl
                    data[idx * 6 + 4].SetPositionUv(q.BottomRight, new Vector3(uv.BottomRight, texIndex)); //br
                    data[idx * 6 + 5].SetPositionUv(q.BottomLeft, new Vector3(uv.BottomLeft, texIndex)); //bl

                    if (i < len - 1) {
                        var k = password ? '*' : _inputText[i + 1];
                        _font.Kernings.TryGetValue((c, k), out var kern);
                        zero.X += kern * _fontScale;
                    }

                    zero.X += glyph.Advance * _fontScale;
                    idx += 1;
                    charCount++;
                    continue;
            }
        }

        _caretStops[end - start] = zero.X;

        if (caretX < 0) {
            caretX = zero.X;
        }
        
        _caret.X = (int)(caretX - _caret.Width * 0.5f);
        _caret.Y = CutY * 3;

        var selectionX = (int)_caretStops[Math.Clamp(SelectionStart - start, 0, end - start)];
        var selectionEndX = (int)_caretStops[Math.Clamp(SelectionEnd - start, 0, end - start)];
        _selection.Visible = HasSelection;
        _selection.X = selectionX;
        _selection.Resize(selectionEndX - selectionX, _textBox.Height - CutY * 2);

        EnsureBufferLength(_vertexCount = charCount * 6);
        SetGraphicsBuffer();
        
        if (_isCaretActive) {
            ResetCaretBlink();
        }
    }
    
    private (int start, int end) GetVisibleRange(float maxWidth) {
        var len = _inputText.Length;
        if (len == 0 || maxWidth <= 0) {
            return (0, 0);
        }

        var caret = _caretIndex;
        var start = Math.Clamp(_startIndex, 0, len);

        // Caret moved left of the window
        if (caret < start) {
            start = caret;
        }

        // Caret moved right of the window: drop characters off the left until it fits
        var width = 0f;
        for (var i = start; i < caret; i++) {
            width += GetCharWidth(i);
        }

        while (start < caret && width > maxWidth) {
            width -= GetCharWidth(start);
            start++;
        }

        // Text got shorter (or scrolled back to the end): pull earlier characters in while the tail still fits
        for (var i = caret; i < len; i++) {
            width += GetCharWidth(i);
        }

        while (start > 0 && width + GetCharWidth(start - 1) <= maxWidth) {
            start--;
            width += GetCharWidth(start);
        }

        // Everything from start that fits
        var end = start;
        width = 0f;
        while (end < len && width + GetCharWidth(end) <= maxWidth) {
            width += GetCharWidth(end);
            end++;
        }

        return (start, Math.Max(end, caret));
    }
    
    private float GetCharWidth(int index) {
        var password = _password && !_isDefaultText;
        var c = password ? '*' : _inputText[index];
        var next = index < _inputText.Length - 1 ? (password ? '*' : _inputText[index + 1]) : '\0';
        return _font.GetCharWidth(_fontScale, c, next);
    }

    protected override bool CustomHitbox(Vector2i pos) => pos.X > 0 && pos.X < _textBox.Width && pos.Y > 0 && pos.Y < _textBox.Height;

    private void OnMouseDown(MouseEvent args) {
        if (!IsFocused) {
            if (!_clickActivate) {
                return;
            }

            Focus();
        }

        MoveCaret(GetMouseIndex(), args.ShiftKey);
        _isSelecting = true;
        _nextDragScrollTime = Stage.GameTime.TotalMs + DragScrollStart;
    }

    private void UpdateMouseSelection() {
        if (Stage is null || Stage.Mouse.IsButtonUp(MouseButton.Button1)) {
            _isSelecting = false;
            return;
        }

        var index = GetMouseIndex();
        var mouseX = GetRelativeMousePosition().X;
        var time = Stage.GameTime.TotalMs;

        // Held at an edge, scroll towards the hidden text. Starts inside the box, it can be against the edge of the screen
        var atLeft = mouseX < CutX * 3;
        var atRight = mouseX > _width - CutX * 3;
        if ((atLeft || atRight) && time >= _nextDragScrollTime) {
            index = Math.Clamp(index + (atLeft ? -1 : 1), 0, _inputText.Length);
            _nextDragScrollTime = time + DragScrollDelay;
        }

        if (index != _caretIndex) {
            MoveCaret(index, true);
        }
    }

    /// <summary> Closest caret position to the mouse, out of the visible ones </summary>
    private int GetMouseIndex() {
        var mouseX = GetRelativeMousePosition().X;
        var stop = 0;
        while (stop + 1 < _caretStopCount && mouseX > (_caretStops[stop] + _caretStops[stop + 1]) * 0.5f) {
            stop++;
        }

        return _startIndex + stop;
    }

    private void MoveCaret(int index, bool select) {
        _caretIndex = index;
        if (!select) {
            _selectionAnchor = index;
        }

        FillData();
    }

    private bool DeleteSelection() {
        if (!HasSelection) {
            return false;
        }

        DeleteRange(SelectionStart, SelectionEnd);
        return true;
    }

    private void DeleteRange(int start, int end) {
        _inputText.Remove(start, end - start);
        _caretIndex = _selectionAnchor = start;
    }

    private void CopySelection() {
        if (HasSelection && !_password) {
            Toolkit.Clipboard.SetClipboardText(_inputText.ToString(SelectionStart, SelectionEnd - SelectionStart));
        }
    }
    
    void ITextInput.OnManualTextInput(Key key) {
        var ctrl = Stage.Keyboard.IsOnlyCtrlDown();
        var shift = Stage.Keyboard.IsShiftDown();

        switch (key) {
            case Key.Backspace:
                if (!DeleteSelection() && _caretIndex > 0) {
                    DeleteRange(_caretIndex - 1, _caretIndex);
                }
                FillData();
                break;
            case Key.Delete:
                if (!DeleteSelection() && _caretIndex < _inputText.Length) {
                    DeleteRange(_caretIndex, _caretIndex + 1);
                }
                FillData();
                break;
            case Key.C when ctrl:
                CopySelection();
                break;
            case Key.X when ctrl && !_password:
                CopySelection();
                DeleteSelection();
                FillData();
                break;
            case Key.V when ctrl && Toolkit.Clipboard.GetClipboardFormat() == ClipboardFormat.Text:
                var text = Toolkit.Clipboard.GetClipboardText();

                if (string.IsNullOrEmpty(text)) {
                    return;
                }

                foreach (var input in text) { // Not ideal for long pastes but need to filter for invalid characters
                    AddChar(input);
                }
                
                FillData();
                break;
            case Key.A when ctrl:
                _selectionAnchor = 0;
                MoveCaret(_inputText.Length, true);
                break;
            case Key.LeftArrow:
                MoveCaret(HasSelection && !shift ? SelectionStart : Math.Max(_caretIndex - 1, 0), shift);
                break;
            case Key.RightArrow:
                MoveCaret(HasSelection && !shift ? SelectionEnd : Math.Min(_caretIndex + 1, _inputText.Length), shift);
                break;
        }
    }

    void ITextInput.OnTextInput(ReadOnlySpan<char> text) {
        if (text.Length != 1) {
            return;
        }
        
        AddChar(text[0]);
        
        FillData();
    }

    private void AddChar(char input) {
        if (char.IsControl(input)) return;
        if (char.IsWhiteSpace(input) && input != ' ') return;
        if (!_font.Glyphs.ContainsKey(input)) return;

        DeleteSelection();
        if (_inputText.Length == _maxCharacters) return;
        
        _inputText.Insert(_caretIndex, input);
        _selectionAnchor = ++_caretIndex;
    }

    public bool HasText(bool ignoreWhitespace) {
        if (ignoreWhitespace) {
            return !string.IsNullOrWhiteSpace(_inputText.ToString());
        }
        
        return _inputText.Length > 0;
    }

    public void Focus() => Stage.Focus = this;

    public void UnFocus(bool clearText = false) {
        if (IsFocused) {
            Stage.Focus = null;
        }

        if (clearText) {
            SetDefault();
            MoveCaret(_inputText.Length, false);
        }
    }

    private void OnFocusIn() {
        AddEventListener(Event.EnterFrame, OnFrameEnter);
        _isCaretActive = true;
        _onFocus?.Invoke(); // caret is shown and its blink reset by FillData below

        ClearIfDefault();
        
        MoveCaret(_inputText.Length, false);
    }

    private void OnFocusOut() {
        _isCaretActive = false;
        _isSelecting = false;
        _caret.Visible = false;
        _onUnfocus?.Invoke();

        if (_inputText.Length == 0) {
            SetDefault();
        }
        
        RemoveEventListener(Event.EnterFrame, OnFrameEnter);
        
        MoveCaret(_inputText.Length, false);
    }

    private static void OnFocusMove(FocusEvent args) {
        if (args.Direction is FocusDirection.Left or FocusDirection.Right) { // they move the caret
            args.PreventDefault();
        }
    }
    
    public void InsertText(string text) {
        ClearIfDefault();
        DeleteSelection();
        
        var count = Math.Clamp(text.Length, 0, _maxCharacters - _inputText.Length);
        _inputText.Insert(_caretIndex, text.AsSpan(0, count));
        MoveCaret(_caretIndex + count, false);
    }

    public void SetText(string text) {
        if (text == string.Empty) {
            SetDefault();
            MoveCaret(_inputText.Length, false);
            return;
        }
        
        _inputText.Clear();
        _isDefaultText = false;
        _inputText.Append(text, 0, Math.Min(text.Length, _maxCharacters));
        MoveCaret(_inputText.Length, false);
    }

    private void ClearIfDefault() {
        if (!_isDefaultText) {
            return;
        }
        
        _inputText.Clear();
        _caretIndex = _selectionAnchor = 0;
        _isDefaultText = false;
    }

    private void SetDefault() {
        _inputText.Clear();
        _inputText.Append(_defaultText);
        _isDefaultText = true;
    }
}