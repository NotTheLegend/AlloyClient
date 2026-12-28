using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using OpenTK.Platform;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> A window in the middle of the screen, nothing else can be used until it's closed </summary>
public abstract class EditorWindow : Container {

    private const int PaddingX = 9;
    private const int TitleHeight = 21;
    private const int PaddingBottom = 9;
    private const int Gap = 6;
    private const int ButtonGap = 10;

    private readonly Container _content = new() { X = PaddingX, Y = TitleHeight };
    private readonly string _title;
    private int _height;

    public int WindowWidth { get; private set; }
    public int WindowHeight { get; private set; }

    public event Action Closed;

    protected EditorWindow(string title) => _title = title;

    protected void AddRow(DisplayObject row) {
        row.Y = _height;
        _height += row.Height + Gap;
        _content.AddChild(row);
    }

    /// <summary> Has to be called after everything else was added </summary>
    protected void AddButtons(string confirm, string cancel, uint confirmColor = EditorStyle.ButtonColor, float fontSize = 12) {
        var row = new Container();
        var confirmButton = row.AddChild(new EditorButton(confirm, Confirm, fontSize, confirmColor));
        row.AddChild(new EditorButton(cancel, Close, fontSize)).X = confirmButton.Width + ButtonGap;
        AddRow(row);

        var title = EditorStyle.CreateText(_title, 10, EditorStyle.TitleColor);
        WindowWidth = Math.Max(_content.Width, title.Width) + PaddingX * 2;
        WindowHeight = TitleHeight + _height - Gap + PaddingBottom;
        title.X = (WindowWidth - title.Width) / 2;
        title.Y = 2;

        AddChild(new DropShadowRect(EditorStyle.Shadow, WindowWidth, WindowHeight));
        AddChild(EditorStyle.CreateSlice(EditorStyle.WindowBackground, WindowWidth, WindowHeight));
        AddChild(title);
        AddChild(_content);
    }

    public void OnKey(Key key) {
        switch (key) {
            case Key.Return or Key.KeypadEnter when CanUseEnter:
                Confirm();
                break;
            case Key.Escape:
                Close();
                break;
        }
    }

    protected virtual bool CanUseEnter => true; // to confirm

    /// <summary> The first input, it can be typed in without clicking it </summary>
    public virtual void FocusFirst() { }

    /// <returns> False when something about it is wrong, it stays open </returns>
    protected abstract bool OnConfirm();

    private void Confirm() {
        if (OnConfirm()) {
            Close();
        }
    }

    private void Close() => Closed?.Invoke();
}
