using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Ui.MapEditor.Tools;

namespace AlloyClient.Ui.MapEditor.Panels;

public sealed class Toolbar : Container {

    public const int BarWidth = 42;

    private const int IconSize = 34;
    private const int IconX = 4;
    private const int IconY = 16;
    private const int IconGap = 3;
    private const int SelectionMargin = 2;
    private const int TooltipWidth = 400;

    private static readonly (ToolId Id, string Description)[] Tools = [
        (ToolId.Select, "Keybind: M\nHold Shift while dragging to use.\nEscape to unselect.\nDelete to delete tiles in selection."),
        (ToolId.Pencil, "Keybind: B\nCtrl + Scroll to change brush size."),
        (ToolId.Eraser, "Keybind: E\nCtrl + Scroll to change brush size."),
        (ToolId.Picker, "Keybind: I"),
        (ToolId.Bucket, "Keybind: G\nCtrl + Click to replace all of them."),
        (ToolId.Line, "Keybind: L\nNot implemented"),
        (ToolId.Shape, "Keybind: U\nDraw shapes with your brush.\nCtrl + Scroll to change brush size."),
        (ToolId.Edit, "Keybind: D\nCan only edit names of objects for now... (useful for Signs)")
    ];

    public readonly int BarHeight = IconY + Tools.Length * (IconSize + IconGap) + SelectionMargin;

    private readonly Editor _editor;
    private readonly Dictionary<ToolId, ToolIcon> _icons = [];
    private readonly ObjectRect _selection = EditorStyle.CreateIcon(EditorStyle.ElementSelection, IconSize + SelectionMargin * 2, IconSize + SelectionMargin * 2);

    public Toolbar(Editor editor) {
        _editor = editor;
        AddChild(new DropShadowRect(EditorStyle.Shadow, BarWidth, BarHeight));
        AddChild(EditorStyle.CreateSlice(EditorStyle.ToolbarBackground, BarWidth, BarHeight));

        var title = EditorStyle.CreateText("Tools", 8, EditorStyle.TitleColor);
        title.X = (BarWidth - title.Width) / 2;
        title.Y = 1;
        AddChild(title);

        for (var i = 0; i < Tools.Length; i++) {
            var (id, description) = Tools[i];
            var icon = _icons[id] = new ToolIcon(id, description);
            icon.X = IconX;
            icon.Y = IconY + i * (IconSize + IconGap);
            icon.AddEventListener(MouseEvent.LeftClick, () => _editor.SetTool(id));
            AddChild(icon);
        }

        AddChild(_selection);
        Refresh();
    }

    public void Refresh() {
        foreach (var (id, icon) in _icons) {
            icon.SetSelected(id == _editor.Tool.Id);
        }

        var selected = _icons[_editor.Tool.Id];
        _selection.X = selected.X - SelectionMargin;
        _selection.Y = selected.Y - SelectionMargin;
    }

    private sealed class ToolIcon : Container {

        private readonly ObjectRect _icon;

        public ToolIcon(ToolId id, string description) {
            MouseChildren = false;
            _icon = AddChild(EditorStyle.CreateIcon($"MapEditor/Tool{id}", IconSize, IconSize));

            var tooltip = new TextTooltip(id.ToString(), description, TooltipWidth);
            AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(tooltip));
            AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(tooltip));
            AddEventListener(Event.RemovedFromStage, () => TooltipManager.RemoveTooltip(tooltip));
        }

        public void SetSelected(bool isSelected) => _icon.ColorTransformation = isSelected ? Transforms.Default : Transforms.Dark;
    }
}
