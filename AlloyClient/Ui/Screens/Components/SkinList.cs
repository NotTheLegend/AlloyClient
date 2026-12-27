using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AppEngine;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class SkinList : UiContainer {

    private enum SkinFilter {
        All,
        Owned,
        Locked
    }

    public const int PanelWidth = Settings.DefaultScreenWidth - NewCharacterScreen.SideMargin * 2 - ClassDetails.PanelWidth - NewCharacterScreen.PanelGap;
    private const int Margin = 21;
    private const int Columns = 10;
    private const int Rows = 6;
    private const int Gap = 5;
    private const int GridWidth = Columns * (SkinRect.Size + Gap) - Gap;
    private const int GridHeight = Rows * (SkinRect.Size + Gap) - Gap;
    private const int GridY = 56;
    private const int Padding = 2; // for the outlines
    private const int DividerHeight = 2;
    private const int FilterGap = 20;
    private const int StatusGap = 2;
    private const int ButtonGap = 10;
    private const string ClassicName = "Classic";
    private const int Price = 1000; // same for all skins, the server doesn't send prices

    private const uint OwnedColor = 0x55FF55;
    private const uint LockedColor = 0xFF5555;
    private const uint PurchasingColor = 0xB3B3B3;

    public ushort SelectedSkin => _selectedSkins.GetValueOrDefault(_classType); // 0 = classic
    public ushort FocusedType => (_hovered ?? _selected).Type; // skin under the mouse or the selected one, the class itself for classic
    public bool CanUseSelected => _selected.Owned;

    private readonly ScrollableContainerV _list;
    private readonly ColorRect _divider = new(new ColorRectConfig { Width = GridWidth, Height = DividerHeight, Color = Color.RGB(NewCharacterScreen.OutlineColor) });
    private readonly SimpleText _noSkins;
    private readonly FilterButton[] _filters;
    private readonly SimpleText _name;
    private readonly SimpleText _status;
    private readonly BuyButton _buyButton;
    private readonly List<SkinRect> _skins = [];
    private readonly Dictionary<ushort, ushort> _selectedSkins = [];
    private SkinFilter _filter;
    private ushort _classType;
    private SkinRect _selected;
    private SkinRect _hovered;
    private Vector2i _openedAt; // mouse position
    private ushort _purchasing; // 0 = none

    public SkinList() {
        _filters = [CreateFilter(SkinFilter.All), CreateFilter(SkinFilter.Owned), CreateFilter(SkinFilter.Locked)];

        _list = AddChild(new ScrollableContainerV(new ScrollableContainerConfig {
            X = Margin - Padding, Y = GridY - Padding, Width = GridWidth + 18, Height = GridHeight + Padding * 2, Padding = Padding, ScrollbarMargin = 0
        }));
        _list.Content.X = Padding;

        _noSkins = AddChild(new SimpleText(new TextConfig {
            Text = "no skins here", X = PanelWidth / 2, Y = GridY + GridHeight / 2, FontSize = 18, FontType = FontType.Bold, Color = Color.RGB(PurchasingColor), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle
        }));

        const int textY = 503;
        _name = AddChild(new SimpleText(new TextConfig { FontSize = 23, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Y = textY }));
        _status = AddChild(new SimpleText(new TextConfig { FontSize = 23, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Y = textY }));

        _buyButton = AddChild(new BuyButton("Buy for", 18, Price, Currency.Gold));
        _buyButton.Y = textY + 1;
        _buyButton.AddEventListener(MouseEvent.LeftClick, Purchase);
    }

    protected override void OnAddedToStage() => _openedAt = Stage.Mouse.GetMousePosition();

    public void SetClass(ushort classType, ushort skin) {
        _selectedSkins[classType] = skin;
        SetClass(classType);
    }

    public void SetClass(ushort classType) {
        _classType = classType;
        _selected = _hovered = null;
        if (Stage != null) {
            _openedAt = Stage.Mouse.GetMousePosition();
        }

        _skins.Clear();

        AddSkin(0, classType, ClassicName);
        foreach (var skin in ObjectLibrary.TypeToSkins.Where(skin => skin.Item1 == classType).Select(skin => skin.Item2).Order()) {
            var properties = ObjectLibrary.TypeToObjectProps[skin];
            if (Settings.ShowAllSkins || !properties.NoSkinSelect || IsOwned(skin) || skin == SelectedSkin) {
                AddSkin(skin, skin, properties.DisplayName);
            }
        }

        SetFilter(_filter);
    }

    private FilterButton CreateFilter(SkinFilter filter) {
        var button = AddChild(new FilterButton());
        button.Y = 21;
        button.AddEventListener(MouseEvent.LeftClick, () => SetFilter(filter));
        return button;
    }

    private void SetFilter(SkinFilter filter) {
        _filter = filter;
        _list.Content.RemoveChildren();

        var owned = _skins.Where(skin => skin.Owned && filter != SkinFilter.Locked).ToArray();
        var locked = _skins.Where(skin => !skin.Owned && filter != SkinFilter.Owned).ToArray();
        var y = AddRows(owned, 0);
        if (owned.Length > 0 && locked.Length > 0) {
            _divider.Y = y;
            _list.Content.AddChild(_divider);
            y += DividerHeight + Gap;
        }

        AddRows(locked, y);
        _noSkins.Visible = owned.Length + locked.Length == 0;
        UpdateFilters();

        var range = _list.Content.Height + Padding * 2 - _list.ViewHeight;
        _list.SetPosition(range > 0 && _selected.Parent != null ? (_selected.Y + SkinRect.Size / 2 - _list.ViewHeight / 2) / (float)range : 0);
    }

    private int AddRows(SkinRect[] skins, int y) {
        for (var i = 0; i < skins.Length; i++) {
            skins[i].X = i % Columns * (SkinRect.Size + Gap);
            skins[i].Y = y + i / Columns * (SkinRect.Size + Gap);
            _list.Content.AddChild(skins[i]);
        }

        return y + (skins.Length + Columns - 1) / Columns * (SkinRect.Size + Gap);
    }

    private void UpdateFilters() {
        var owned = _skins.Count(skin => skin.Owned);
        int[] counts = [_skins.Count, owned, _skins.Count - owned];
        var x = Margin;
        for (var i = 0; i < _filters.Length; i++) {
            _filters[i].Update($"{(SkinFilter)i} {counts[i]}", i == (int)_filter);
            _filters[i].X = x;
            x += _filters[i].Width + FilterGap;
        }
    }

    private void AddSkin(ushort skin, ushort type, string name) {
        var rect = new SkinRect(type, name, IsOwned(type));
        rect.AddEventListener(MouseEvent.LeftClick, () => Select(rect, skin));
        rect.AddEventListener(MouseEvent.MouseOver, args => {
            if (args.Coords != _openedAt) { // clicking a class can put a skin under the mouse, that one waits until it moves
                SetHovered(rect);
            }
        });
        rect.AddEventListener(MouseEvent.MouseMove, () => SetHovered(rect));
        rect.AddEventListener(MouseEvent.MouseOut, () => {
            if (_hovered == rect) { // the next one gets its mouse over before this
                SetHovered(null);
            }
        });
        _skins.Add(rect);

        if (skin == SelectedSkin) {
            Select(rect, skin);
        }
    }

    private void Select(SkinRect rect, ushort skin) {
        _selected?.SetSelected(false);
        _selected = rect;
        rect.SetSelected(true);
        _selectedSkins[_classType] = skin;
        UpdateFocus();
    }

    private void SetHovered(SkinRect rect) {
        if (rect == _hovered) {
            return;
        }

        _hovered = rect;
        UpdateFocus();
    }

    private void UpdateFocus() {
        var rect = _hovered ?? _selected;
        var purchasing = !rect.Owned && rect.Type == _purchasing;
        _name.SetText($"{rect.SkinName} -");
        _status.SetText(rect.Owned ? "owned" : purchasing ? "purchasing..." : "locked");
        _status.SetColor(Color.RGB(rect.Owned ? OwnedColor : purchasing ? PurchasingColor : LockedColor));
        _buyButton.Visible = rect == _selected && !rect.Owned && _purchasing == 0; // the mouse can't get to it from one that's only hovered

        var width = _name.Width + StatusGap + _status.Width + (_buyButton.Visible ? ButtonGap + _buyButton.Width : 0);
        _name.X = (PanelWidth - width) / 2;
        _status.X = _name.X + _name.Width + StatusGap;
        _buyButton.X = _status.X + _status.Width + ButtonGap;

        DispatchEvent(new Event(Event.Changed));
    }

    private bool IsOwned(ushort type) => Settings.UnlockAllSkins || type == _classType || GlobalData.TryGet<CharacterListData>(out var list) && list.OwnedSkins.Contains(type);

    /// <summary> To be called when the account's data changes </summary>
    public void UpdateOwned() {
        foreach (var skin in _skins) {
            skin.SetOwned(IsOwned(skin.Type)); // stays where it is until the list is built again
        }

        UpdateFilters();
        UpdateFocus();
    }

    private void Purchase() {
        if (GlobalData.TryGet<AccountData>(out var account) && account.Stats.Credits < Price) {
            DialogManager.Enqueue(new Dialog("Not Enough Gold", "You do not have enough gold for this skin.", new DialogOption("Ok")));
            return;
        }

        _purchasing = _selected.Type;
        UpdateFocus();

        AddEventListener(AppRequests.PurchaseSkin(_purchasing), response => {
            _purchasing = 0;
            UpdateOwned();

            if (!response.Success) {
                GlobalData.Remove<AppRequestFailedFlag>();
                DialogManager.Enqueue(new Dialog("Purchase Error", response.Message, new DialogOption("Ok")));
            }
        });
    }

    private class FilterButton : Sprite {

        private const uint SelectedColor = 0xFFFFFF;
        private const uint HoverColor = 0xFFDC85;
        private const uint IdleColor = 0x9B9B9B;

        private readonly SimpleText _text;
        private bool _selected;

        public FilterButton() {
            TabEnabled = true;
            _text = AddChild(new SimpleText(new TextConfig { FontSize = 18, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3) }));
            AddEventListener(MouseEvent.MouseOver, () => SetOver(true));
            AddEventListener(MouseEvent.MouseOut, () => SetOver(false));
        }

        public void Update(string text, bool selected) {
            _selected = selected;
            _text.SetText(text);
            SetOver(false);
        }

        private void SetOver(bool over) => _text.SetColor(Color.RGB(_selected ? SelectedColor : over ? HoverColor : IdleColor));
    }

    private class SkinRect : Sprite {

        public const int Size = 65;
        private const int OutlineSize = 2;
        private const int LockSize = 18;

        private const uint BackgroundColor = 0x282828;
        private const uint BackgroundHoverColor = 0x464646;
        private const uint SelectedColor = 0xFFFF8F;

        public readonly ushort Type;
        public readonly string SkinName;

        public bool Owned { get; private set; }

        private readonly ObjectRect _lock;
        private bool _selected;
        private bool _over;

        public SkinRect(ushort type, string name, bool owned) {
            Type = type;
            SkinName = name;
            MouseChildren = false;
            TabEnabled = true;

            AddChild(new ObjectRect(new ObjectRectConfig {
                Texture = TextureHelper.Create(ObjectLibrary.TypeToTextureData[type].AnimatedTextures.FaceDown[0], TextureType.GameAtlas),
                X = Size / 2,
                Y = Size / 2,
                Width = Size,
                Height = Size,
                Anchor = UiAnchor.Middle,
            }));
            _lock = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 0, 3), Width = LockSize, Height = LockSize }));
            SetOwned(owned);
            Draw();

            AddEventListener(MouseEvent.MouseOver, () => SetOver(true));
            AddEventListener(MouseEvent.MouseOut, () => SetOver(false));
        }

        public void SetSelected(bool selected) {
            _selected = selected;
            Draw();
        }

        private void SetOver(bool over) {
            _over = over;
            Draw();
        }

        public void SetOwned(bool owned) {
            Owned = owned;
            _lock.Visible = !owned;
        }

        private void Draw() {
            var fill = _over || _selected ? BackgroundHoverColor : BackgroundColor;
            var g = Graphics;
            g.Clear();
            g.SetOutline(OutlineSize, _selected ? SelectedColor : fill);
            g.BeginFill(fill);
            g.DrawRect(0, 0, Size, Size);
            g.EndFill();
        }
    }
}