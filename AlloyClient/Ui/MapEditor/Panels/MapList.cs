using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> The maps that are open, clicking one shows it </summary>
public sealed class MapList : Container {

    public const int PanelWidth = 150;
    public const int PanelHeight = 150;

    private const int ListX = 4;
    private const int ListY = 20;
    private const int ListHeight = PanelHeight - ListY - 5;
    private const int ListWidth = PanelWidth - EditorScrollbar.BarWidth - ListX * 2 - 2;
    private const int SlotGap = 4;

    private readonly Editor _editor;
    private readonly Action<MapModel> _onClose;
    private readonly Container _list = new() { X = ListX, Y = ListY, Scissor = new ScissorRect(0, 0, ListWidth, ListHeight) };
    private readonly EditorScrollbar _scrollbar = new() { X = PanelWidth - EditorScrollbar.BarWidth - 4, Y = ListY };
    private readonly List<MapSlot> _slots = [];

    /// <param name="onClose"> For when it's clicked, the map is still open </param>
    public MapList(Editor editor, Action<MapModel> onClose) {
        _editor = editor;
        _onClose = onClose;

        AddChild(new DropShadowRect(EditorStyle.Shadow, PanelWidth, PanelHeight));
        AddChild(EditorStyle.CreateSlice(EditorStyle.SelectorBackground, PanelWidth, PanelHeight));
        var title = EditorStyle.CreateText("Select map", 9, EditorStyle.TitleColor, true);
        title.X = (PanelWidth - title.Width) / 2;
        title.Y = 1;
        AddChild(title);
        AddChild(_list);
        AddChild(_scrollbar);
        AddEventListener(MouseEvent.ScrollVertical, _scrollbar.OnWheel);
        Refresh();
    }

    /// <summary> For when a map is opened, closed or shown </summary>
    public void Refresh() {
        foreach (var slot in _slots) {
            _list.RemoveChild(slot);
        }

        _slots.Clear();
        for (var i = 0; i < _editor.Maps.Count; i++) {
            var map = _editor.Maps[i];
            var slot = new MapSlot(map, i + 1, ListWidth, map == _editor.Map, () => _onClose(map));
            slot.AddEventListener(MouseEvent.LeftClick, () => _editor.Show(map));
            _slots.Add(_list.AddChild(slot));
        }

        _scrollbar.Resize(ListHeight, _slots.Count * (MapSlot.SlotHeight + SlotGap));
    }

    public void Update() {
        _scrollbar.Update();
        for (var i = 0; i < _slots.Count; i++) {
            _slots[i].Y = i * (MapSlot.SlotHeight + SlotGap) - _scrollbar.Position;
            _slots[i].Update();
        }
    }

    private sealed class MapSlot : Container {

        public const int SlotHeight = 17;

        private const int BackgroundX = 18;
        private const int CloseSize = 12;
        private const int FontSize = 10;

        private readonly MapModel _map;
        private readonly int _number;
        private readonly int _nameWidth;
        private readonly SimpleText _id;
        private readonly SimpleText _name;

        public MapSlot(MapModel map, int number, int width, bool isSelected, Action onClose) {
            _map = map;
            _number = number;
            _nameWidth = width - BackgroundX - CloseSize - 2;
            var color = isSelected ? EditorStyle.TitleColor : EditorStyle.ButtonColor;

            var background = EditorStyle.CreateSlice(EditorStyle.MapSlotBackground, _nameWidth, SlotHeight);
            background.X = BackgroundX;
            AddChild(background);
            _id = AddChild(EditorStyle.CreateText("", FontSize, color));
            _name = AddChild(EditorStyle.CreateText("", FontSize, color));

            // Has its own listener, but the click also gets to the slot
            var close = new Container { X = width - CloseSize, Y = (SlotHeight - CloseSize) / 2, MouseChildren = false };
            var icon = close.AddChild(EditorStyle.CreateIcon(EditorStyle.CloseIcon, CloseSize, CloseSize));
            EditorStyle.AddHover(close, icon);
            var tooltip = new TextTooltip("Close", "Save map before closing!", 300);
            close.AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(tooltip));
            close.AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(tooltip));
            close.AddEventListener(Event.RemovedFromStage, () => TooltipManager.RemoveTooltip(tooltip));
            close.AddEventListener(MouseEvent.LeftClick, (MouseEvent args) => {
                args.StopPropagation();
                onClose();
            });
            AddChild(close);
            Update();
        }

        public void Update() {
            SetText(_id, $"{_number}.{(_map.IsUnsaved ? " *" : "")}");
            SetText(_name, _map.Name);
            _name.X = BackgroundX + Math.Max(2, (_nameWidth - _name.Width) / 2);
        }

        private static void SetText(SimpleText label, string text) {
            if (label.Text != text) {
                label.SetText(text);
                label.Y = (SlotHeight - label.Height) / 2;
            }
        }
    }
}
