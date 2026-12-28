using Alloy.UiLib.BuiltIn;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> A text to edit, with what it is in front of it </summary>
public sealed class LabeledInput : Container {

    private const int Gap = 3;

    private readonly TextInput _input;

    public bool IsFocused => _input.IsFocused;
    public string Value => _input.Text.Trim();

    /// <summary> 0 when it isn't one </summary>
    public int Number => int.TryParse(Value, out var number) ? number : 0;

    public LabeledInput(string label, int width, byte maxCharacters, int labelWidth = 0, float fontSize = 13) {
        var text = EditorStyle.CreateText(label, fontSize);
        AddChild(text);

        _input = new TextInput(new InputConfig {
            X = Math.Max(labelWidth, text.Width) + Gap, Width = width, FontSize = fontSize, Font = EditorStyle.Font, Color = Color.RGB(EditorStyle.TextColor), MaxCharacters = maxCharacters
        });
        AddChild(_input);
        text.Y = (_input.Height - text.Height) / 2;
    }

    public void SetValue(string value) {
        if (Value != value) {
            _input.SetText(value);
        }
    }

    public void Focus() => _input.Focus();
}
