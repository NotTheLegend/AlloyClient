using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> The elements that are bound to the number keys </summary>
public sealed class HotkeysPanel : Container {

    public const int PanelWidth = 30;

    private const int Count = 10;
    private const int IconSize = 16;
    private const int Padding = 7;
    private const int Gap = 6;
    private const int SelectionMargin = 2;

    private readonly Editor _editor;
    private readonly (DrawType Type, ushort Element)?[] _hotkeys = new (DrawType, ushort)?[Count];
    private int _selected = -1;

    public int PanelHeight { get; private set; }

    public HotkeysPanel(Editor editor) => _editor = editor;

    public void Bind(int number, DrawType type, ushort element) {
        _hotkeys[number] = (type, element);
        Refresh();
    }

    public void Use(int number) {
        if (_hotkeys[number] is not { } hotkey) {
            return;
        }

        _editor.Brush.DrawType = hotkey.Type;
        _editor.Brush.SetElement(hotkey.Type, hotkey.Element);
        _selected = number;
        Refresh();
    }

    private void Refresh() {
        RemoveChildren();

        var background = AddChild(new Sprite());
        var y = Padding;
        for (var i = 1; i <= Count; i++) {
            var number = i % Count; // 0 is the last one, like on the keyboard
            if (_hotkeys[number] is not { } hotkey) {
                continue;
            }

            if (number == _selected) {
                var selection = AddChild(new Sprite { X = Padding - SelectionMargin, Y = y - SelectionMargin, MouseEnabled = false });
                selection.Graphics.LineStyle(2, 0xFFFFFF);
                selection.Graphics.DrawRect(0, 0, IconSize + SelectionMargin * 2, IconSize + SelectionMargin * 2);
            }

            var slot = new Container { X = Padding, Y = y, MouseChildren = false };
            slot.AddChild(ElementTextures.CreateIcon(hotkey.Type, hotkey.Element, IconSize));
            var label = slot.AddChild(EditorStyle.CreateText(number.ToString(), 10, 0xFFFFFF, true));
            label.X = (IconSize - label.Width) / 2;
            label.Y = (IconSize - label.Height) / 2;
            slot.AddEventListener(MouseEvent.LeftClick, () => Use(number));
            AddChild(slot);
            y += IconSize + Gap;
        }

        PanelHeight = y - Gap + Padding;
        background.Graphics.BeginFill(EditorStyle.PanelColor, EditorStyle.PanelAlpha);
        background.Graphics.DrawCutRect(0, 0, PanelWidth, PanelHeight, 3);
        background.Graphics.EndFill();
    }
}
