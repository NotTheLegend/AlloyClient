using System;
using System.Text;
using Alloy.Common;
using Alloy.UiLib.Core;
using Alloy.UiLib.Data;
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

public sealed class TextInput : CompositeShape {

    public const string BoxLookup = "textBox";

    private const int CutX = 2;
    private const int CutY = 2;

    internal static TextInput ActiveInput;
    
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
    private int _caretIndex = -1;
    private bool _isCaretActive = false;
    private double _lastCaretUpdateTime;
    private int _startIndex;
    private readonly float[] _caretStops;
    private int _caretStopCount;

    private Vector2i _mousePosition;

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

        TextureId = TextureType.Text;

        _inputText.Append(config.DefaultText);
        
        var caretConfig = new TextConfig { Text = "|", FontSize = config.FontSize, FontType = config.FontType, Font = config.Font, Color = config.Color, OutlineStyle = config.OutlineStyle, GlowStyle = config.GlowStyle };
        _caret = new SimpleText(caretConfig);
        _caret.Visible = false;
        _caret.ScaleX = 0.6f;
        AddChild(_caret);
        
        var rectConfig = new NineSliceConfig { Width = _width, Height = (int)(_font.LineHeight * _fontScale) + CutY * 3, SliceData = BoxLookup, CutX = CutX, CutY = CutY};
        _textBox = new NineSliceRect(rectConfig);
        AddChild(_textBox);
        
        HitboxType = CollisionType.Custom;
        
        AddEventListener(MouseEvent.LeftClick, OnMouseClick);

        _maxVertexCount = (_maxCharacters + 1) * 6;
        _caretStops = new float[_maxCharacters + 1]; // one per character plus the end of text
        
        EnsureBufferLength(_maxVertexCount);
        SetColorChannel1(_color = config.Color);
        SetColorChannel2(_effects.Outline.Color);
        SetColorChannel3(_effects.Glow.Color);
        SetVertexExtra(_effects.Pack(_font, _fontScale));
        
        FillData();
    }
    
    public void SetColor(Color color) {
        if (color == _color) {
            return;
        }

        _color = color;
        EnsureBufferLength(_maxVertexCount);
        SetColorChannel1(color);
        EnsureBufferLength(_vertexCount);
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
    
    private void ApplyEffects() { // todo: just grab buffer and do manually instead of looping 5 times
        EnsureBufferLength(_maxVertexCount);
        SetColorChannel2(_effects.Outline.Color);
        SetColorChannel3(_effects.Glow.Color);
        SetVertexExtra(_effects.Pack(_font, _fontScale));
        EnsureBufferLength(_vertexCount);
    }
    
    private void OnFrameEnter() {
        if (!_isCaretActive) return;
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
                    
                    float layer = _font.LayerOf(glyph); // page in the font texture array

                    data[idx * 6 + 0].SetPositionUv(q.TopLeft, new Vector3(uv.X0, uv.Y0, layer)); //tl
                    data[idx * 6 + 1].SetPositionUv(q.TopRight, new Vector3(uv.X1, uv.Y0, layer)); //tr
                    data[idx * 6 + 2].SetPositionUv(q.BottomRight, new Vector3(uv.X1, uv.Y1, layer)); //br
                    data[idx * 6 + 3].SetPositionUv(q.TopLeft, new Vector3(uv.X0, uv.Y0, layer)); //tl
                    data[idx * 6 + 4].SetPositionUv(q.BottomRight, new Vector3(uv.X1, uv.Y1, layer)); //br
                    data[idx * 6 + 5].SetPositionUv(q.BottomLeft, new Vector3(uv.X0, uv.Y1, layer)); //bl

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

        var caret = _caretIndex == -1 ? len : _caretIndex;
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

    protected override bool CustomHitbox(Vector2i pos) {
        _mousePosition = pos;
        return pos.X > 0 && pos.X < _textBox.Width && pos.Y > 0 && pos.Y < _textBox.Height;
    }

    private void OnMouseClick(MouseEvent args) {
        if (ActiveInput != this && _clickActivate) {
            ActiveInput?.UnFocus();
            Focus();
        }
        
        SetCaretIndex();
    }

    private void SetCaretIndex() {
        if (_caretStopCount == 0) {
            return;
        }
        
        var mouseX = _mousePosition.X;
        var stop = 0;
        while (stop + 1 < _caretStopCount && mouseX > (_caretStops[stop] + _caretStops[stop + 1]) * 0.5f) {
            stop++;
        }

        var index = _startIndex + stop;
        _caretIndex = index >= _inputText.Length ? -1 : index; // -1 means end of text

        FillData();
    }
    
    internal void OnManualTextInput(Key key) {
        switch (key) {
            case Key.Backspace when _inputText.Length > 0:
                if (_caretIndex == -1) {
                    _inputText.Remove(_inputText.Length - 1, 1);
                } else if (_caretIndex > 0) {
                    _caretIndex--;
                    _inputText.Remove(_caretIndex, 1);
                }
                FillData();
                break;
            case Key.Delete when _caretIndex < _inputText.Length && _caretIndex >= 0:
                _inputText.Remove(_caretIndex, 1);
                if (_caretIndex == _inputText.Length) {
                    _caretIndex = -1;
                }
                FillData();
                break;
            case Key.C when Stage.Keyboard.IsOnlyCtrlDown() && Toolkit.Clipboard.GetClipboardFormat() == ClipboardFormat.Text:
                //todo
                //Toolkit.Clipboard.SetClipboardText();
                break;
            case Key.V when Stage.Keyboard.IsOnlyCtrlDown() && Toolkit.Clipboard.GetClipboardFormat() == ClipboardFormat.Text:
                var text = Toolkit.Clipboard.GetClipboardText();

                if (string.IsNullOrEmpty(text)) {
                    return;
                }
                
                var span = text.AsSpan(0, Math.Min(text.Length, _maxCharacters - _inputText.Length));
                
                foreach (var input in span) { // Not ideal for long pastes but need to filter for invalid characters
                    AddChar(input);
                }
                
                FillData();
                break;
            case Key.A when Stage.Keyboard.IsOnlyCtrlDown():
                //todo
                break;
            case Key.LeftArrow:
                if (_caretIndex > 0) {
                    _caretIndex--;
                    FillData();
                }

                if (_caretIndex == -1) {
                    _caretIndex = _inputText.Length - 1;
                    FillData();
                }
                break;
            case Key.RightArrow:
                if (_caretIndex != -1) {
                    _caretIndex++;

                    if (_caretIndex == _inputText.Length) {
                        _caretIndex = -1;
                    }
                    FillData();
                }
                break;
        }
    }

    internal void OnTextInput(ReadOnlySpan<char> text) {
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
        if (_inputText.Length == _maxCharacters) return;
        
        if (_caretIndex == -1) {
            _inputText.Append(input);
        } else {
            _inputText.Insert(_caretIndex, input);
            _caretIndex++;
        }
    }

    public bool HasText(bool ignoreWhitespace) {
        if (ignoreWhitespace) {
            return !string.IsNullOrWhiteSpace(_inputText.ToString());
        }
        
        return _inputText.Length > 0;
    }

    public void Focus() {
        if (ActiveInput != this) {
            ActiveInput?.UnFocus();
            ActiveInput = this;
        }
        
        _isCaretActive = true;
        _caretIndex = -1;
        _onFocus?.Invoke(); // caret is shown and its blink reset by FillData below

        ClearIfDefault();
        
        AddEventListener(Event.EnterFrame, OnFrameEnter);
        
        FillData();
    }

    public void UnFocus(bool clearText = false) {
        ActiveInput = null;
        _isCaretActive = false;
        _caretIndex = -1;
        _caret.Visible = false;
        _onUnfocus?.Invoke();

        if (clearText)
            _inputText.Clear();
        
        if (_inputText.Length == 0) {
            SetDefault();
        }
        
        RemoveEventListener(Event.EnterFrame, OnFrameEnter);
        
        FillData();
    }
    
    public void InsertText(string text) {
        ClearIfDefault();
        
        var count = Math.Clamp(text.Length, 0, _maxCharacters - _inputText.Length);

        if (_caretIndex == -1) {
            _inputText.Append(text, 0, count);
        } else {
            _inputText.Insert(_caretIndex, text.AsSpan(0, count));
            _caretIndex += count;
        }

        FillData();
    }

    public void SetText(string text) {
        if (text == string.Empty) {
            SetDefault();
            return;
        }
        
        _inputText.Clear();
        _isDefaultText = false;
        _caretIndex = -1;
        _inputText.Append(text, 0, Math.Min(text.Length, _maxCharacters));
        FillData();
    }

    private void ClearIfDefault() {
        if (!_isDefaultText) {
            return;
        }
        
        _inputText.Clear();
        _isDefaultText = false;
    }

    private void SetDefault() {
        _caretIndex = -1;
        _inputText.Clear();
        _inputText.Append(_defaultText);
        _isDefaultText = true;
    }
}