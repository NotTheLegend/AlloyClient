using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Elements;

public sealed class TextInputField : Container {

    public const int FieldHeight = 117;
    private const int FieldWidth = 317;

    public string Text => _input.Text;
    public bool HasError => _error.Text != "";
    public bool IsFocused => _input.IsFocused;

    private readonly TextInput _input;
    private readonly SimpleText _error;

    public TextInputField(string name, bool password) {
        AddChild(new SimpleText(new TextConfig {
            Text = name, FontSize = 24, FontType = FontType.Bold, Color = Color.RGB(0xB3B3B3), GlowStyle = new GlowStyle(Color.Black, 3)
        }));

        _error = new SimpleText(new TextConfig { FontSize = 16, Color = Color.RGB(0xFC8642), GlowStyle = new GlowStyle(Color.Black, 3), Y = 80 });
        AddChild(_error);

        _input = new TextInput(new InputConfig {
            Y = 38, Width = FieldWidth, FontSize = 24, Color = Color.RGB(0xB3B3B3), Password = password, OnFocus = () => SetError("")
        });
        AddChild(_input);
    }

    public void SetError(string error) => _error.SetText(error);

    public void Focus() => _input.Focus();
}