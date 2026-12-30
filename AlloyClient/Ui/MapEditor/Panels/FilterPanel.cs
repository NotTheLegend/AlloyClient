using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Utils;
using AlloyClient.Assets.Libraries;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Ui.MapEditor.Panels;

/// <summary>
/// To only see some of the objects: what they are, where they're from, and in another tab everything else in their xml.
/// The position is the left side of the list of elements, it opens next to the tools. There are hundreds of options, so only the ones that can be seen have a row
/// </summary>
public sealed class FilterPanel : Container {

    private const int PanelWidth = 230;
    private const int MaxHeight = 620;
    private const int ButtonGap = 4;
    private const int Padding = 7;
    private const int ContentY = 20;
    private const int ContentWidth = PanelWidth - Padding * 2;
    private const int Gap = 4;
    private const int KindColumns = 2;
    private const int KindGap = 3;
    private const int ListWidth = ContentWidth - EditorScrollbar.BarWidth - 2;
    private const string SearchHint = "Find in this list...";

    private readonly Editor _editor;
    private readonly ElementsPanel _elements;
    private readonly EditorButton _button;
    private readonly Container _content = new() { X = -Toolbar.BarWidth - ButtonGap - PanelWidth, Visible = false };
    private readonly DropShadowRect _shadow = new(EditorStyle.Shadow);
    private readonly NineSliceRect _background = EditorStyle.CreateSlice(EditorStyle.SettingsBackground);
    private readonly SimpleText _count = EditorStyle.CreateText("0 objects", 13);
    private readonly Toggle[] _kinds = new Toggle[ObjectKinds.All.Length];
    private readonly Toggle _originsTab;
    private readonly Toggle _detailsTab;
    private readonly TextInput _search;
    private readonly SimpleText _hint = EditorStyle.CreateText(" ", 11, EditorStyle.ButtonColor);
    private readonly Container _list = new();
    private readonly EditorScrollbar _scrollbar = new();

    private readonly List<OptionRow> _rows = [];
    private readonly List<(FilterSection Section, FilterOption Option)> _entries = []; // without an option it's the title of the section
    private bool _isShowingDetails;
    private string _shownSearch = "";
    private int _shownCount = -1;
    private int _shownPosition = -1;
    private int _listHeight = OptionRow.RowHeight;

    private ElementFilter Filter => _elements.Filter;

    public bool IsOpen => Visible && _content.Visible;

    /// <summary> How far it goes to the left </summary>
    public int UsedWidth => !Visible ? 0 : IsOpen ? -_content.X : -_button.X;

    public FilterPanel(Editor editor, ElementsPanel elements) {
        _editor = editor;
        _elements = elements;

        _button = AddChild(new EditorButton("Filter", () => _content.Visible = !_content.Visible));
        _button.X = -_button.Width - ButtonGap;

        _content.AddChild(_shadow);
        _content.AddChild(_background);
        var title = _content.AddChild(EditorStyle.CreateText("Object filter", 9, EditorStyle.TitleColor));
        title.X = (PanelWidth - title.Width) / 2;
        title.Y = 2;

        var reset = _content.AddChild(new EditorButton("Reset", OnReset));
        reset.X = PanelWidth - Padding - reset.Width;
        reset.Y = ContentY;
        _count.X = Padding;
        _count.Y = ContentY + (reset.Height - _count.Height) / 2;
        _content.AddChild(_count);

        var y = ContentY + reset.Height + Gap;
        const int kindWidth = (ContentWidth - KindGap * (KindColumns - 1)) / KindColumns;
        for (var i = 0; i < _kinds.Length; i++) {
            var kind = i;
            var (name, description, _) = ObjectKinds.All[i];
            _kinds[i] = _content.AddChild(new Toggle(name, kindWidth, () => OnKindClick(kind), description));
            _kinds[i].X = Padding + i % KindColumns * (kindWidth + KindGap);
            _kinds[i].Y = y + i / KindColumns * (Toggle.ToggleHeight + KindGap);
        }

        y += (_kinds.Length + KindColumns - 1) / KindColumns * (Toggle.ToggleHeight + KindGap) + Gap * 2;
        const int tabWidth = ContentWidth / 2;
        _originsTab = _content.AddChild(new Toggle("Where from", tabWidth, () => OpenTab(false), "Dungeons and other places they belong to"));
        _detailsTab = _content.AddChild(new Toggle("Details", tabWidth, () => OpenTab(true), "Everything that's in their xml"));
        _originsTab.X = Padding;
        _detailsTab.X = Padding + tabWidth;
        _originsTab.Y = _detailsTab.Y = y;

        y += Toggle.ToggleHeight + Gap;
        _search = _content.AddChild(new TextInput(new InputConfig {
            X = Padding, Y = y, Width = ContentWidth, FontSize = 13, Font = EditorStyle.Font, Color = Color.RGB(EditorStyle.TextColor), DefaultText = SearchHint, MaxCharacters = 30
        }));
        _hint.X = Padding;
        _hint.Y = y + _search.Height + Gap;
        _content.AddChild(_hint);

        _list.X = Padding;
        _list.Y = _scrollbar.Y = _hint.Y + _hint.Height + Gap;
        _scrollbar.X = PanelWidth - Padding - EditorScrollbar.BarWidth;
        _content.AddChild(_list);
        _content.AddChild(_scrollbar);
        _content.AddEventListener(MouseEvent.ScrollVertical, _scrollbar.OnWheel);
        AddChild(_content);
        OpenTab(false);
    }

    /// <param name="maxHeight"> What's left on the screen </param>
    public void Resize(int maxHeight) {
        var height = Math.Min(maxHeight, MaxHeight);
        _shadow.Resize(PanelWidth, height);
        _background.Resize(PanelWidth, height);
        _listHeight = Math.Max(OptionRow.RowHeight, height - _list.Y - Padding);
        _list.Scissor = new ScissorRect(0, 0, ListWidth, _listHeight);
        UpdateScrollbar();
    }

    private void UpdateScrollbar() {
        _scrollbar.Resize(_listHeight, _entries.Count * OptionRow.RowHeight);
        _shownPosition = -1;
    }

    #region Clicks

    private void OpenTab(bool showDetails) {
        _isShowingDetails = showDetails;
        _originsTab.Show(!showDetails);
        _detailsTab.Show(showDetails);
        _hint.SetText(showDetails ? "Click: only with it. Again: only without it" : "Click one or more of them");
        _scrollbar.SetPosition(0);
        ShowEntries();
    }

    private void OnKindClick(int kind) {
        Filter.ToggleKind(kind);
        OnFilterChanged();
    }

    private void OnReset() {
        Filter.Reset();
        OnFilterChanged();
    }

    private void OnRowClick(OptionRow row) {
        if (row.Option == null) {
            row.Section.IsOpen = !row.Section.IsOpen;
            ShowEntries();
        } else {
            Filter.Toggle(row.Section, row.Option);
            OnFilterChanged();
        }
    }

    private void OnFilterChanged() {
        _elements.OnFilterChanged();
        ShowKinds();
        ShowEntries();
    }

    #endregion

    private void ShowKinds() {
        for (var i = 0; i < _kinds.Length; i++) {
            _kinds[i].Show(Filter.IsKindSelected(i), Filter.GetKindCount(i));
        }
    }

    /// <summary> Everything that was found is shown, even if its section is closed </summary>
    private void ShowEntries() {
        _entries.Clear();
        foreach (var section in _isShowingDetails ? Filter.Details : Filter.Origins) {
            var options = section.Options.Where(IsShown).ToArray();
            if (options.Length == 0) {
                continue;
            }

            _entries.Add((section, null));
            if (section.IsOpen || _shownSearch != "") {
                _entries.AddRange(options.Select(option => (section, option)));
            }
        }

        UpdateScrollbar();
        return;

        // Places without any of the selected kinds would only be in the way
        bool IsShown(FilterOption option) => option.Text.Contains(_shownSearch, StringComparison.OrdinalIgnoreCase) && (option.Count > 0 || option.State != FilterState.Any);
    }

    public void Update() {
        Visible = _editor.Brush.DrawType == DrawType.Objects; // the others don't have any options
        if (!IsOpen) {
            return;
        }

        if (!Filter.IsLoaded && EditorLibrary.IsLoaded) {
            Filter.Load();
            OnFilterChanged();
        }

        var search = !_search.IsFocused && _search.Text == SearchHint ? "" : _search.Text;
        if (_shownSearch != search) {
            _shownSearch = search;
            _scrollbar.SetPosition(0);
            ShowEntries();
        }

        if (_shownCount != _elements.ElementCount) {
            _shownCount = _elements.ElementCount;
            _count.SetText($"{_shownCount} objects");
        }

        _scrollbar.Update();
        if (_shownPosition != _scrollbar.Position) {
            _shownPosition = _scrollbar.Position;
            UpdateRows();
        }
    }

    private void UpdateRows() {
        var count = _listHeight / OptionRow.RowHeight + 2; // two of them can be cut off
        while (_rows.Count < count) {
            var row = new OptionRow(ListWidth);
            row.AddEventListener(MouseEvent.LeftClick, () => OnRowClick(row));
            _rows.Add(_list.AddChild(row));
        }

        var first = _shownPosition / OptionRow.RowHeight;
        for (var i = 0; i < _rows.Count; i++) {
            var row = _rows[i];
            row.Visible = first + i < _entries.Count;
            row.Y = i * OptionRow.RowHeight - _shownPosition % OptionRow.RowHeight;
            if (row.Visible) {
                row.Show(_entries[first + i].Section, _entries[first + i].Option, _shownSearch != "");
            }
        }
    }

    /// <summary> A button that stays on. Can have a number at the end </summary>
    private sealed class Toggle : Container {

        public const int ToggleHeight = 19;

        private const int PaddingX = 6;
        private const int TooltipWidth = 240;

        private readonly int _width;
        private readonly NineSliceRect _selection;
        private readonly SimpleText _text;
        private readonly SimpleText _count = EditorStyle.CreateText("", 11, EditorStyle.InputColor);

        public Toggle(string text, int width, Action onClick, string description) {
            _width = width;
            MouseChildren = false;
            var background = AddChild(EditorStyle.CreateSlice(EditorStyle.CheckboxTitleBackground, width, ToggleHeight));
            _selection = AddChild(EditorStyle.CreateSlice(EditorStyle.SelectorSelection, width, ToggleHeight));
            _text = AddChild(EditorStyle.CreateText(text, 13));
            _text.X = PaddingX;
            _text.Y = (ToggleHeight - _text.Height) / 2;
            AddChild(_count);

            EditorStyle.AddHover(this, background, _selection, _text, _count);
            AddEventListener(MouseEvent.LeftClick, onClick);
            var tooltip = new TextTooltip(text, description, TooltipWidth);
            AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(tooltip));
            AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(tooltip));
            AddEventListener(Event.RemovedFromStage, () => TooltipManager.RemoveTooltip(tooltip));
            Show(false);
        }

        public void Show(bool isSelected, int? count = null) {
            _selection.Visible = isSelected;
            _text.SetColor(Color.RGB(isSelected ? EditorStyle.TitleColor : EditorStyle.ButtonColor));
            _count.SetText(count?.ToString() ?? "");
            _count.X = _width - _count.Width - PaddingX;
            _count.Y = (ToggleHeight - _count.Height) / 2;
        }
    }

    /// <summary> An option or the title of a section, it shows another one after scrolling </summary>
    private sealed class OptionRow : Container {

        public const int RowHeight = 18;

        private const int BoxSize = 14;
        private const int BoxX = 6;
        private const int TextX = BoxX + BoxSize + 5;
        private const int MaxTextLength = 26;
        private const uint RequiredColor = 0x5FA85F;

        private readonly int _width;
        private readonly NineSliceRect _box = EditorStyle.CreateSlice(EditorStyle.CheckboxBackground, BoxSize, BoxSize);
        private readonly SimpleText _mark = EditorStyle.CreateText("", 13, EditorStyle.TextColor, true);
        private readonly SimpleText _text = EditorStyle.CreateText("", 13);
        private readonly SimpleText _count = EditorStyle.CreateText("", 11, EditorStyle.InputColor);

        public FilterSection Section { get; private set; }
        public FilterOption Option { get; private set; }

        public OptionRow(int width) {
            _width = width;
            MouseChildren = false;
            AddChild(new ColorRect(new ColorRectConfig { Width = width, Height = RowHeight, Alpha = 0 })); // the gaps can be clicked too
            _box.X = BoxX;
            _box.Y = (RowHeight - BoxSize) / 2;
            AddChild(_box);
            AddChild(_mark);
            AddChild(_text);
            AddChild(_count);
            EditorStyle.AddHover(this, _box, _mark, _text, _count);
        }

        public void Show(FilterSection section, FilterOption option, bool isSearching) {
            Section = section;
            Option = option;
            _box.Visible = option != null;
            if (option == null) {
                var active = section.ActiveCount > 0 ? $"{section.ActiveCount} used" : "";
                SetTexts(section.IsOpen || isSearching ? "-" : "+", section.Title, active, EditorStyle.TitleColor);
                return;
            }

            var (mark, color) = option.State switch {
                FilterState.Required => ("+", RequiredColor),
                FilterState.Excluded => ("-", EditorStyle.DangerColor),
                _ => ("", EditorStyle.TextColor)
            };
            var text = option.Text.Length > MaxTextLength ? $"{option.Text[..(MaxTextLength - 2)]}.." : option.Text;
            SetTexts(mark, text, option.Count.ToString(), color);
        }

        private void SetTexts(string mark, string text, string count, uint color) {
            SetText(_mark, mark);
            SetText(_text, text);
            SetText(_count, count);
            _mark.SetColor(Color.RGB(color));
            _text.SetColor(Color.RGB(color));
            _mark.X = BoxX + (BoxSize - _mark.Width) / 2;
            _text.X = TextX;
            _count.X = _width - _count.Width - 3;
        }

        private static void SetText(SimpleText label, string text) {
            if (label.Text != text) {
                label.SetText(text);
                label.Y = (RowHeight - label.Height) / 2;
            }
        }
    }
}
