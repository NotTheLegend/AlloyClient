using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;
using AlloyClient.Assets.Libraries;
using AlloyClient.Display;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary> Everything that can be put on the map. There are thousands of them, so only the ones that can be seen have a slot </summary>
public sealed class ElementsPanel : Container {

    public const int PanelWidth = 185;

    private const int Columns = 4;
    private const int SlotGap = 2;
    private const int SlotDistance = ElementSlot.Size + SlotGap;
    private const int ListX = 5;
    private const int SearchY = 19;
    private const int SearchWidth = PanelWidth - ListX * 2;
    private const int BottomMargin = 6;
    private const string SearchHint = "Enter name to find...";

    private readonly Editor _editor;
    private readonly DropShadowRect _shadow = new(EditorStyle.Shadow);
    private readonly NineSliceRect _background = EditorStyle.CreateSlice(EditorStyle.ElementsBackground);
    private readonly SimpleText _title = EditorStyle.CreateText("", 9, EditorStyle.TitleColor);
    private readonly TextInput _search;
    private readonly Container _list = new();
    private readonly EditorScrollbar _scrollbar = new();

    private readonly List<ElementSlot> _slots = [];
    private int _listHeight;
    private int _shownPosition = -1;

    public readonly ElementFilter Filter = new();
    private bool _isFilterChanged = true;
    private bool _wasLibraryLoaded;
    private ushort[] _elements = [];
    private DrawType _type;
    private ushort _selected;

    private ElementSlot _hovered;
    private ElementTooltip _tooltip;
    private (DrawType Type, ushort Element)? _tooltipElement;

    public int ElementCount => _elements.Length;

    /// <summary> What the mouse is over, null when it's nothing </summary>
    public (DrawType Type, ushort Element)? HoveredElement => _hovered is { Visible: true } ? (_hovered.Type, _hovered.Element) : null;

    public ElementsPanel(Editor editor) {
        _editor = editor;
        AddChild(_shadow);
        AddChild(_background);

        _title.Y = 2;
        AddChild(_title);

        _search = new TextInput(new InputConfig {
            X = ListX, Y = SearchY, Width = SearchWidth, FontSize = 13, Font = EditorStyle.Font, Color = Color.RGB(EditorStyle.TextColor), DefaultText = SearchHint, MaxCharacters = 50
        });
        AddChild(_search);

        _list.X = ListX;
        _list.Y = _search.Y + _search.Height + 3;
        AddChild(_list);

        _scrollbar.X = PanelWidth - EditorScrollbar.BarWidth - 4;
        _scrollbar.Y = _list.Y;
        AddChild(_scrollbar);

        AddEventListener(MouseEvent.ScrollVertical, _scrollbar.OnWheel);
        AddEventListener(Event.RemovedFromStage, HideTooltip);
    }

    public void Resize(int height) {
        _shadow.Resize(PanelWidth, height);
        _background.Resize(PanelWidth, height);
        _listHeight = Math.Max(SlotDistance, height - _list.Y - BottomMargin);
        _list.Scissor = new ScissorRect(0, 0, Columns * SlotDistance, _listHeight);
        UpdateScrollbar();
        _shownPosition = -1;
    }

    private void AddSlot() {
        var slot = new ElementSlot { Visible = false };
        slot.AddEventListener(MouseEvent.LeftClick, () => OnSlotClick(slot));
        slot.AddEventListener(MouseEvent.MouseOver, () => _hovered = slot);
        slot.AddEventListener(MouseEvent.MouseOut, () => {
            if (_hovered == slot) {
                _hovered = null;
            }
        });
        _slots.Add(slot);
        _list.AddChild(slot);
    }

    /// <summary> Clicking the selected one again leaves nothing selected </summary>
    private void OnSlotClick(ElementSlot slot) {
        var brush = _editor.Brush;
        brush.SetElement(slot.Type, brush.GetElement(slot.Type) == slot.Element ? MapTileData.GetEmpty(slot.Type) : slot.Element);
    }

    private void UpdateScrollbar() => _scrollbar.Resize(_listHeight, (_elements.Length + Columns - 1) / Columns * SlotDistance);

    /// <summary> For when the options of <see cref="Filter"/> change </summary>
    public void OnFilterChanged() => _isFilterChanged = true;

    public void Update() {
        var search = _search.Text;
        if (!_search.IsFocused && search == SearchHint) {
            search = "";
        }

        if (Filter.Name != search) {
            Filter.Name = search;
            _isFilterChanged = true;
        }

        if (!_wasLibraryLoaded && EditorLibrary.IsLoaded) { // properties can't be looked at before
            _wasLibraryLoaded = _isFilterChanged = true;
        }

        var brush = _editor.Brush;
        if (_isFilterChanged || _type != brush.DrawType) {
            _isFilterChanged = false;
            _type = brush.DrawType;
            _elements = ElementTextures.GetAll(_type).Where(element => Filter.Matches(_type, element)).ToArray();
            _title.SetText(_type == DrawType.Objects && Filter.HasActiveOptions ? "Preview (filtered)" : "Preview"); // the filter could be closed
            _title.X = (PanelWidth - _title.Width) / 2;
            _scrollbar.SetPosition(0);
            UpdateScrollbar();
            _selected = MapTileData.GetEmpty(_type);
            _shownPosition = -1;
        }

        if (_selected != brush.Element) {
            _selected = brush.Element;
            _shownPosition = -1;
            ScrollToSelected();
        }

        _scrollbar.Update();
        if (_shownPosition != _scrollbar.Position) {
            _shownPosition = _scrollbar.Position;
            UpdateSlots();
        }

        UpdateTooltip();
    }

    /// <summary> It can also be selected with a hotkey or from the map </summary>
    private void ScrollToSelected() {
        var index = Array.IndexOf(_elements, _selected);
        if (index == -1) {
            return;
        }

        var y = index / Columns * SlotDistance;
        if (y < _scrollbar.Position) {
            _scrollbar.SetPosition(y);
        } else if (y + SlotDistance > _scrollbar.Position + _listHeight) {
            _scrollbar.SetPosition(y + SlotDistance - _listHeight);
        }
    }

    private void UpdateSlots() {
        // Not in Resize, that's also called while this is being added to the stage and nothing can be added to it then
        var count = (_listHeight / SlotDistance + 2) * Columns; // two of the rows can be cut off
        while (_slots.Count < count) {
            AddSlot();
        }

        var firstRow = _shownPosition / SlotDistance;
        for (var i = 0; i < _slots.Count; i++) {
            var index = firstRow * Columns + i;
            var slot = _slots[i];
            slot.Visible = index < _elements.Length;
            slot.X = i % Columns * SlotDistance;
            slot.Y = i / Columns * SlotDistance - _shownPosition % SlotDistance;
            if (slot.Visible) {
                slot.SetElement(_type, _elements[index]);
                slot.SetSelected(_elements[index] == _selected);
            }
        }
    }

    private void UpdateTooltip() {
        if (_tooltipElement == HoveredElement) {
            return;
        }

        HideTooltip();
        _tooltipElement = HoveredElement;
        if (_tooltipElement is { } hovered) {
            TooltipManager.AddTooltip(_tooltip = new ElementTooltip(hovered.Type, hovered.Element));
        }
    }

    private void HideTooltip() {
        _tooltipElement = null;
        if (_tooltip != null) {
            TooltipManager.RemoveTooltip(_tooltip);
            _tooltip = null;
        }
    }
}
