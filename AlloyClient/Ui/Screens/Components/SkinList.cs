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

    public const int ListHeight = 118;

    private const int Padding = 8;
    private const int Gap = 6;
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

    private readonly ScrollableContainerH _list;
    private readonly SimpleText _name;
    private readonly SimpleText _status;
    private readonly BuyButton _buyButton;
    private readonly int _width;
    private readonly List<SkinRect> _skins = [];
    private readonly Dictionary<ushort, ushort> _selectedSkins = [];
    private ushort _classType;
    private SkinRect _selected;
    private SkinRect _hovered;
    private ushort _purchasing; // 0 = none

    public SkinList(int width) {
        _width = width;
        AddChild(new ColorRect(new ColorRectConfig { Width = width, Height = ListHeight, Color = Color.RGB(NewCharacterScreen.BoxColor) }));

        _list = new ScrollableContainerH(new ScrollableContainerConfig { Width = width, Height = ListHeight, Padding = Padding }, true);
        _list.Content.Y = Padding;
        AddChild(_list);

        const int textY = Padding + SkinRect.Size + 4;
        _name = AddChild(new SimpleText(new TextConfig { FontSize = 21, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Y = textY }));
        _status = AddChild(new SimpleText(new TextConfig { FontSize = 21, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Y = textY }));

        _buyButton = AddChild(new BuyButton("Buy for", 18, Price, Currency.Gold));
        _buyButton.Y = textY + 1;
        _buyButton.AddEventListener(MouseEvent.LeftClick, Purchase);
    }

    public void SetClass(ushort classType) {
        _classType = classType;
        _selected = _hovered = null;
        _list.Content.RemoveChildren();
        _skins.Clear();

        AddSkin(0, classType, ClassicName);
        foreach (var skin in ObjectLibrary.TypeToSkins.Where(skin => skin.Item1 == classType).Select(skin => skin.Item2).Order()) {
            var properties = ObjectLibrary.TypeToObjectProps[skin];
            if (Settings.ShowAllSkins || !properties.NoSkinSelect || IsOwned(skin)) {
                AddSkin(skin, skin, properties.DisplayName);
            }
        }

        _list.SetPosition(0);
    }

    private void AddSkin(ushort skin, ushort type, string name) {
        var rect = new SkinRect(type, name, IsOwned(type));
        rect.X = _skins.Count * (SkinRect.Size + Gap);
        rect.AddEventListener(MouseEvent.LeftClick, () => Select(rect, skin));
        rect.AddEventListener(MouseEvent.MouseOver, () => SetHovered(rect));
        rect.AddEventListener(MouseEvent.MouseOut, () => {
            if (_hovered == rect) { // the next one gets its mouse over before this
                SetHovered(null);
            }
        });
        _skins.Add(_list.Content.AddChild(rect));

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
        _name.X = (_width - width) / 2;
        _status.X = _name.X + _name.Width + StatusGap;
        _buyButton.X = _status.X + _status.Width + ButtonGap;

        DispatchEvent(new Event(Event.Changed));
    }

    private bool IsOwned(ushort type) => Settings.UnlockAllSkins || type == _classType || GlobalData.TryGet<CharacterListData>(out var list) && list.OwnedSkins.Contains(type);

    private void Purchase() {
        if (GlobalData.TryGet<AccountData>(out var account) && account.Stats.Credits < Price) {
            DialogManager.Enqueue(new Dialog("Not Enough Gold", "You do not have enough gold for this skin.", new DialogOption("Ok")));
            return;
        }

        _purchasing = _selected.Type;
        UpdateFocus();

        AddEventListener(AppRequests.PurchaseSkin(_purchasing), response => {
            _purchasing = 0;
            foreach (var skin in _skins) {
                skin.SetOwned(IsOwned(skin.Type));
            }

            UpdateFocus();

            if (!response.Success) {
                DialogManager.Enqueue(new Dialog("Purchase Error", response.Message, new DialogOption("Ok")));
            }
        });
    }

    private class SkinRect : Sprite {

        public const int Size = 62;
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