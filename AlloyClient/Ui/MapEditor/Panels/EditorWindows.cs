namespace AlloyClient.Ui.MapEditor.Panels;

public sealed class NewMapWindow : EditorWindow {

    private const int LabelWidth = 48;
    private const int DefaultSize = 256;

    private readonly Editor _editor;
    private readonly LabeledInput _name = new("Name:", 140, 40, LabelWidth);
    private readonly LabeledInput _width = new("Width:", 80, 9, LabelWidth);
    private readonly LabeledInput _height = new("Height:", 80, 9, LabelWidth);

    public NewMapWindow(Editor editor) : base("New Map") {
        _editor = editor;
        _name.SetValue($"Map {editor.Maps.Count + 1}");
        _width.SetValue(DefaultSize.ToString());
        _height.SetValue(DefaultSize.ToString());
        AddRow(_name);
        AddRow(_width);
        AddRow(_height);
        AddButtons("Ok", "Close");
    }

    public override void FocusFirst() => _name.Focus();

    protected override bool OnConfirm() {
        if (_name.Value == "" || !ResizeWindow.CheckSize(_editor, _width.Number, _height.Number)) {
            return false;
        }

        _editor.Open(new MapModel(_name.Value, _width.Number, _height.Number));
        return true;
    }
}

public sealed class ResizeWindow : EditorWindow {

    private const int LabelWidth = 48;

    private readonly Editor _editor;
    private readonly LabeledInput _width = new("Width:", 80, 9, LabelWidth);
    private readonly LabeledInput _height = new("Height:", 80, 9, LabelWidth);

    public ResizeWindow(Editor editor) : base("Change map dimensions") {
        _editor = editor;
        _width.SetValue(editor.Map.Width.ToString());
        _height.SetValue(editor.Map.Height.ToString());
        AddRow(_width);
        AddRow(_height);
        AddRow(EditorStyle.CreateText("This can't be undone", 11, EditorStyle.InputColor));
        AddButtons("Ok", "Close");
    }

    public static bool CheckSize(Editor editor, int width, int height) {
        var error = MapModel.GetSizeError(width, height);
        if (error != null) {
            editor.Notify(error);
        }

        return error == null;
    }

    public override void FocusFirst() => _width.Focus();

    protected override bool OnConfirm() {
        if (!CheckSize(_editor, _width.Number, _height.Number)) {
            return false;
        }

        _editor.Resize(_width.Number, _height.Number);
        return true;
    }
}

/// <summary> For a text, like the name of an object. Can be empty </summary>
public sealed class TextWindow : EditorWindow {

    private readonly LabeledInput _input;
    private readonly Action<string> _onConfirm;

    public TextWindow(string title, string label, string text, byte maxCharacters, Action<string> onConfirm, int width = 180) : base(title) {
        _onConfirm = onConfirm;
        _input = new LabeledInput(label, width, maxCharacters);
        _input.SetValue(text);
        AddRow(_input);
        AddButtons("Ok", "Close");
    }

    public override void FocusFirst() => _input.Focus();

    protected override bool OnConfirm() {
        _onConfirm(_input.Value);
        return true;
    }
}

public sealed class UnsavedWindow : EditorWindow {

    private readonly Action _onConfirm;

    public UnsavedWindow(Action onConfirm) : base("Unsaved changes") {
        _onConfirm = onConfirm;
        AddRow(EditorStyle.CreateText("You have unsaved changes", 14, EditorStyle.TextColor, true));
        AddButtons("Close without saving", "Go back", EditorStyle.DangerColor, 14);
    }

    protected override bool CanUseEnter => false; // too easy to lose everything

    protected override bool OnConfirm() {
        _onConfirm();
        return true;
    }
}
