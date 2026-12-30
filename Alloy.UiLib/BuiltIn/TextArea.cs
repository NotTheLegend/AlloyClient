using System;
using System.Collections.Generic;
using System.Text;
using Alloy.Common;
using Alloy.UiLib.Core;
using OpenTK.Mathematics;
using OpenTK.Platform;

namespace Alloy.UiLib.BuiltIn;

public struct TextAreaConfig {
    public string Text = "";
    public int X = 0;
    public int Y = 0;
    public int Width = 100;
    public int MinHeight = 100;
    public float FontSize = 10;
    public FontType FontType = FontType.Normal;
    public string Font = null;
    public Color Color = Color.White;
    public int MaxCharacters = 1000;

    public TextAreaConfig() { }
}

/// <summary>
/// Text input with several lines. It grows with the text, put it in something that scrolls.
/// Dispatches <see cref="Event.Changed"/> when the text or the caret change
/// </summary>
public sealed class TextArea : Sprite, ITextInput {

    private const int CaretWidth = 2;
    private const double CaretBlinkDelay = 500;

    public string Text => _content.ToString();

    /// <summary> Where the line of the caret is </summary>
    public int CaretTop => _caret.Y;

    public int CaretBottom => _caret.Y + _lineHeight;

    private readonly StringBuilder _content = new();
    private readonly int _width;
    private readonly int _minHeight;
    private readonly int _maxCharacters;
    private readonly int _lineHeight;

    private readonly ColorRect _background; // for the clicks where there's no text
    private readonly Sprite _selection = new();
    private readonly List<ColorRect> _selectionLines = [];
    private readonly SimpleText _text;
    private readonly ColorRect _caret;

    private int _caretIndex;
    private int _selectionAnchor; // selection goes from here to the caret, same as the caret = nothing selected
    private float _verticalX = -1; // where the caret wants to be while it goes up and down
    private bool _isSelecting; // mouse is held
    private double _lastBlink;

    private bool HasSelection => _selectionAnchor != _caretIndex;
    private int SelectionStart => Math.Min(_selectionAnchor, _caretIndex);
    private int SelectionEnd => Math.Max(_selectionAnchor, _caretIndex);

    public TextArea(TextAreaConfig config) {
        X = config.X;
        Y = config.Y;
        _width = config.Width;
        _minHeight = config.MinHeight;
        _maxCharacters = config.MaxCharacters;
        TabEnabled = true;
        FocusRect = false; // it has the caret

        var text = config.Text.Replace("\r", "");
        _content.Append(text, 0, Math.Min(text.Length, _maxCharacters));

        _background = AddChild(new ColorRect(new ColorRectConfig { Alpha = 0 }));
        AddChild(_selection);
        _text = AddChild(new SimpleText(new TextConfig {
            FontSize = config.FontSize, FontType = config.FontType, Font = config.Font, Color = config.Color, MaxWidth = _width - CaretWidth
        }));
        _lineHeight = (int)MathF.Ceiling(_text.LineHeight);
        _caret = AddChild(new ColorRect(new ColorRectConfig { Width = CaretWidth, Height = _lineHeight, Color = config.Color, MouseEnabled = false }));
        _caret.Visible = false;

        AddEventListener(MouseEvent.LeftDown, OnMouseDown);
        AddEventListener(FocusEvent.FocusIn, OnFocusIn);
        AddEventListener(FocusEvent.FocusOut, OnFocusOut);
        AddEventListener(FocusEvent.FocusMove, OnFocusMove);
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, OnEnterFrame));

        _caretIndex = _selectionAnchor = _content.Length;
        UpdateText();
    }

    public void Focus() => Stage.Focus = this;

    private void OnFocusIn() {
        AddEventListener(Event.EnterFrame, OnEnterFrame);
        ShowCaret();
    }

    private void OnFocusOut() {
        RemoveEventListener(Event.EnterFrame, OnEnterFrame);
        _isSelecting = false;
        _caret.Visible = false;
    }

    private static void OnFocusMove(FocusEvent args) {
        if (args.Direction is not (FocusDirection.Next or FocusDirection.Previous)) { // the arrows move the caret
            args.PreventDefault();
        }
    }

    private void OnEnterFrame() {
        if (_isSelecting) {
            UpdateMouseSelection();
        }

        if (Stage.GameTime.TotalMs - _lastBlink >= CaretBlinkDelay) {
            _caret.Visible = !_caret.Visible;
            _lastBlink = Stage.GameTime.TotalMs;
        }
    }

    private void ShowCaret() {
        _caret.Visible = Stage?.Focus == this;
        _lastBlink = Stage.GameTime.TotalMs;
    }

    #region Mouse

    private void OnMouseDown(MouseEvent args) {
        Focus();
        MoveCaret(GetMouseIndex(), args.ShiftKey);
        _isSelecting = true;
    }

    private void UpdateMouseSelection() {
        if (Stage.Mouse.IsButtonUp(MouseButton.Button1)) {
            _isSelecting = false;
            return;
        }

        var index = GetMouseIndex();
        if (index != _caretIndex) {
            MoveCaret(index, true);
        }
    }

    private int GetMouseIndex() {
        var mouse = GetRelativeMousePosition();
        var line = Math.Clamp((int)(mouse.Y / _text.LineHeight), 0, _text.LineCount - 1);
        return _text.GetCaretIndex(line, mouse.X);
    }

    #endregion

    #region Keyboard

    void ITextInput.OnManualTextInput(Key key) {
        var ctrl = Stage.Keyboard.IsOnlyCtrlDown();
        var shift = Stage.Keyboard.IsShiftDown();

        switch (key) {
            case Key.Return or Key.KeypadEnter when !Stage.Keyboard.IsAltDown():
                Insert("\n");
                break;
            case Key.Backspace:
                Delete(_caretIndex - 1);
                break;
            case Key.Delete:
                Delete(_caretIndex);
                break;
            case Key.C when ctrl:
                CopySelection();
                break;
            case Key.X when ctrl && HasSelection:
                CopySelection();
                Delete(_caretIndex);
                break;
            case Key.V when ctrl && Toolkit.Clipboard.GetClipboardFormat() == ClipboardFormat.Text:
                Insert(Toolkit.Clipboard.GetClipboardText());
                break;
            case Key.A when ctrl:
                _selectionAnchor = 0;
                MoveCaret(_content.Length, true);
                break;
            case Key.LeftArrow:
                MoveCaret(HasSelection && !shift ? SelectionStart : Math.Max(_caretIndex - 1, 0), shift);
                break;
            case Key.RightArrow:
                MoveCaret(HasSelection && !shift ? SelectionEnd : Math.Min(_caretIndex + 1, _content.Length), shift);
                break;
            case Key.UpArrow:
                MoveVertically(-1, shift);
                break;
            case Key.DownArrow:
                MoveVertically(1, shift);
                break;
            case Key.Home:
                MoveCaret(_text.GetLineStart(_text.GetLine(_caretIndex)), shift);
                break;
            case Key.End:
                MoveCaret(_text.GetLineEnd(_text.GetLine(_caretIndex)), shift);
                break;
        }
    }

    void ITextInput.OnTextInput(ReadOnlySpan<char> text) => Insert(text.ToString());

    private void Insert(string text) {
        if (string.IsNullOrEmpty(text)) {
            return;
        }

        var valid = new StringBuilder();
        foreach (var c in text) {
            if (c == '\n' || !char.IsControl(c) && _text.HasGlyph(c)) {
                valid.Append(c);
            }
        }

        if (valid.Length == 0) {
            return;
        }

        RemoveSelection();
        var count = Math.Min(valid.Length, _maxCharacters - _content.Length);
        _content.Insert(_caretIndex, valid.ToString(0, count));
        _caretIndex = _selectionAnchor = _caretIndex + count;
        UpdateText();
    }

    /// <summary> The selection if there's one, otherwise the character at the index </summary>
    private void Delete(int index) {
        if (HasSelection) {
            RemoveSelection();
        } else if (index >= 0 && index < _content.Length) {
            _content.Remove(index, 1);
            _caretIndex = _selectionAnchor = index;
        } else {
            return;
        }

        UpdateText();
    }

    private void RemoveSelection() {
        var start = SelectionStart;
        _content.Remove(start, SelectionEnd - start);
        _caretIndex = _selectionAnchor = start;
    }

    private void CopySelection() {
        if (HasSelection) {
            Toolkit.Clipboard.SetClipboardText(_content.ToString(SelectionStart, SelectionEnd - SelectionStart));
        }
    }

    #endregion

    private void MoveVertically(int direction, bool select) {
        var line = _text.GetLine(_caretIndex) + direction;
        if (line < 0 || line >= _text.LineCount) {
            MoveCaret(line < 0 ? 0 : _content.Length, select);
            return;
        }

        var x = _verticalX < 0 ? _text.GetCaretX(_caretIndex) : _verticalX;
        MoveCaret(_text.GetCaretIndex(line, x), select);
        _verticalX = x;
    }

    private void MoveCaret(int index, bool select) {
        _caretIndex = index;
        if (!select) {
            _selectionAnchor = index;
        }

        UpdateCaret();
    }

    private void UpdateText() {
        _text.SetText(_content.ToString());
        _background.Resize(_width, Math.Max(_minHeight, (int)MathF.Ceiling(_text.LineCount * _text.LineHeight)));
        UpdateCaret();
    }

    private void UpdateCaret() {
        _verticalX = -1;
        _caret.X = (int)_text.GetCaretX(_caretIndex);
        _caret.Y = GetLineY(_text.GetLine(_caretIndex));
        ShowCaret();
        UpdateSelection();
        DispatchEvent(new Event(Event.Changed));
    }

    private void UpdateSelection() {
        var firstLine = _text.GetLine(SelectionStart);
        var count = HasSelection ? _text.GetLine(SelectionEnd) - firstLine + 1 : 0;
        while (_selectionLines.Count < count) {
            _selectionLines.Add(_selection.AddChild(new ColorRect(new ColorRectConfig { Color = Color.RGB(0x3399FF), Alpha = 0.4f, MouseEnabled = false })));
        }

        for (var i = 0; i < _selectionLines.Count; i++) {
            var rect = _selectionLines[i];
            rect.Visible = i < count;
            if (!rect.Visible) {
                rect.Y = 0; // or it would still count for our height
                rect.Resize(0, 0);
                continue;
            }

            var line = firstLine + i;
            var left = i == 0 ? (int)_text.GetCaretX(SelectionStart) : 0;
            var right = i == count - 1 ? (int)_text.GetCaretX(SelectionEnd) : _width;
            rect.X = left;
            rect.Y = GetLineY(line);
            rect.Resize(right - left, GetLineY(line + 1) - rect.Y);
        }
    }

    private int GetLineY(int line) => (int)(line * _text.LineHeight);
}
