using System.Collections.Generic;
using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Panels;
using AlloyClient.Ui.Components.Scrollbars;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Utils;
using OpenTK.Platform;

namespace AlloyClient.Game.Components;

/// <summary>
/// Finds any item by name, type, bag or tier, and gets it with the server's /give and /drop.
/// Opened in game with <see cref="Settings.ItemMenu"/> or /items, only by accounts that can use those
/// </summary>
public sealed class ItemMenuView : Overlay {

    private const double CommandCooldown = 550; // the server ignores messages that are closer than 500 ms, except from accounts with the admin flag

    private const int Margin = 20;
    private const int Columns = 14;
    private const int Rows = 8; // only the visible ones exist, there are thousands of items
    private const int Gap = 4;
    private const int GridWidth = Columns * (ItemRect.Size + Gap) - Gap;
    private const int GridHeight = Rows * (ItemRect.Size + Gap) - Gap;
    private const int ScrollbarWidth = 10;
    private const int ScrollbarGap = 8;

    private const int TitleHeight = 32;
    private const int FilterY = TitleHeight + 14;
    private const int FilterHeight = 32;
    private const int FilterGap = 10;
    private const int ListWidth = 170;
    private const int SearchWidth = GridWidth - (ListWidth + FilterGap) * 3;
    private const int GridY = FilterY + FilterHeight + 14;
    private const int FooterY = GridY + GridHeight + 12;
    private const int ButtonWidth = 110;
    private const int ButtonHeight = 32;

    private const int ViewWidth = Margin * 2 + GridWidth + ScrollbarGap + ScrollbarWidth;
    private const int ViewHeight = FooterY + ButtonHeight + 12;

    private const uint TextColor = 0xB3B3B3;
    private const string Help = "Click to get it, Shift + click to drop it on the ground";

    private static readonly (string Name, Func<ItemDesc, bool> Matches)[] Types = [
        ("All Types", _ => true),
        ("Weapons", item => ItemConstants.IsWeapon(item.SlotType)),
        ("Abilities", item => IsAbility(item.SlotType)),
        ("Armor", item => item.SlotType is ItemConstants.LeatherType or ItemConstants.PlateType or ItemConstants.RobeType),
        OfType("Rings", ItemConstants.RingType),
        OfType("Usable & Other", ItemConstants.PotionType),
        OfType("Swords", ItemConstants.SwordType),
        OfType("Daggers", ItemConstants.DaggerType),
        OfType("Bows", ItemConstants.BowType),
        OfType("Wands", ItemConstants.WandType),
        OfType("Staves", ItemConstants.StaffType),
        OfType("Katanas", ItemConstants.KatanaType),
        OfType("Leather Armor", ItemConstants.LeatherType),
        OfType("Heavy Armor", ItemConstants.PlateType),
        OfType("Robes", ItemConstants.RobeType),
        OfType("Tomes", ItemConstants.TomeType),
        OfType("Shields", ItemConstants.ShieldType),
        OfType("Spells", ItemConstants.SpellType),
        OfType("Seals", ItemConstants.SealType),
        OfType("Cloaks", ItemConstants.CloakType),
        OfType("Quivers", ItemConstants.QuiverType),
        OfType("Helms", ItemConstants.HelmType),
        OfType("Poisons", ItemConstants.PoisonType),
        OfType("Skulls", ItemConstants.SkullType),
        OfType("Traps", ItemConstants.TrapType),
        OfType("Orbs", ItemConstants.OrbType),
        OfType("Prisms", ItemConstants.PrismType),
        OfType("Scepters", ItemConstants.ScepterType),
        OfType("Stars", ItemConstants.ShurikenType),
        OfType("Wakizashis", ItemConstants.WakizashiType),
        OfType("Lutes", ItemConstants.LuteType)
    ];

    // Indexed by BagType, named after what the bags look like
    private static readonly (string Name, uint Color)[] Bags = [
        ("Brown", 0xA5682A), ("Pink", 0xF000F0), ("Purple", 0x7B2BC8), ("Basket", 0xC87840), ("Cyan", 0x1E9BFF),
        ("Blue", 0x2A2AE0), ("White", 0xFFFFFF), ("Gold", 0xF0C000), ("Orange", 0xFF7800), ("Red", 0xE02020)
    ];

    private static readonly string[] Tiers = ["All Tiers", "Untiered", "Set Items", ..Enumerable.Range(0, 16).Select(tier => $"Tier {tier}")];

    private readonly ItemDesc[] _items = ObjectLibrary.TypeToItem.Values
        .OrderBy(item => item.SlotType is ItemConstants.PotionType or ItemConstants.AllType) // most of them are dyes and such
        .ThenBy(item => item.SlotType)
        .ThenBy(item => item.Tier == -1 ? int.MaxValue : item.Tier)
        .ThenBy(item => item.DisplayName)
        .ToArray();

    private readonly TextInput _search;
    private readonly DropDownList _type;
    private readonly DropDownList _bag;
    private readonly DropDownList _tier;
    private readonly ItemRect[] _rects = new ItemRect[Columns * Rows];
    private readonly VerticalScrollbar _scrollbar;
    private readonly SimpleText _noItems;
    private readonly SimpleText _status;

    private ItemDesc[] _results = [];
    private string _searched = "";
    private ItemRect _hovered;
    private EquipmentToolTip _tooltip;
    private double _nextCommand;

    private static bool HasCooldown => !GlobalData.TryGet<AccountData>(out var account) || !account.Admin;

    public ItemMenuView() {
        AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 5, new DropShadow(16))).Resize(ViewWidth, ViewHeight);
        AddChild(new SimpleText(new TextConfig {
            Text = "Items", Y = 5, FontSize = 22, FontType = FontType.Bold, Color = Color.RGB(0xB6B6B6), MaxWidth = ViewWidth, Layout = new TextLayout(TextAlign.Center)
        }));
        AddChild(new ColorRect(new ColorRectConfig { X = 1, Y = TitleHeight, Width = ViewWidth - 2, Height = 2, Color = Color.RGB(0x5B5B5B) }));

        for (var i = 0; i < _rects.Length; i++) {
            var rect = _rects[i] = AddChild(new ItemRect());
            rect.X = Margin + i % Columns * (ItemRect.Size + Gap);
            rect.Y = GridY + i / Columns * (ItemRect.Size + Gap);
            rect.AddEventListener(MouseEvent.LeftClick, args => Request(rect.Item, args.ShiftKey));
            rect.AddEventListener(MouseEvent.MouseOver, () => SetHovered(rect));
            rect.AddEventListener(MouseEvent.MouseOut, () => SetHovered(null));
        }

        _noItems = AddChild(new SimpleText(new TextConfig {
            Text = "no items found", X = ViewWidth / 2, Y = GridY + GridHeight / 2, FontSize = 18, FontType = FontType.Bold, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle
        }));

        _scrollbar = AddChild(new VerticalScrollbar(ScrollbarWidth, GridHeight));
        _scrollbar.X = Margin + GridWidth + ScrollbarGap;
        _scrollbar.Y = GridY;
        _scrollbar.AddEventListener(Event.Changed, UpdateRects);

        _status = AddChild(new SimpleText(new TextConfig { X = Margin, Y = FooterY + 6, FontSize = 16, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3) }));

        var close = AddChild(new CutEdgeButton("Close", ButtonWidth, ButtonHeight, 19));
        close.X = ViewWidth - Margin - ButtonWidth;
        close.Y = FooterY;
        close.AddEventListener(MouseEvent.LeftClick, CloseOverlay);

        _search = AddChild(new TextInput(new InputConfig {
            X = Margin, Y = FilterY, Width = SearchWidth, FontSize = 20, Color = Color.RGB(TextColor), MaxCharacters = 50
        }));
        _type = AddFilter(0, Types.Select(type => type.Name).ToArray());
        _bag = AddFilter(1, ["All Bags", ..Bags.Select(bag => $"{bag.Name} Bag")]);
        _tier = AddFilter(2, Tiers);

        ApplyFilters();
    }

    public override void CloseOverlay() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        SetHovered(null);
        MouseChildren = false;
        base.CloseOverlay();
        UserInput.SetManualFocus(true);
    }

    protected override void OnAddedToStage() {
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        AddEventListener(Event.EnterFrame, OnEnterFrame);
        _search.Focus();
        UserInput.SetManualFocus(false); // the chat gives it back when it loses the focus
    }

    protected override void OnRemovedFromStage() {
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        RemoveEventListener(Event.EnterFrame, OnEnterFrame);
        SetHovered(null);
    }

    protected override void OnResize(ResizeEvent args) {
        Scale = Stage.ScreenScale;
        X = (args.Width - (int)(ViewWidth * Scale.X)) / 2;
        Y = (args.Height - (int)(ViewHeight * Scale.Y)) / 2;
    }

    private void OnKeyDown(KeyboardEvent args) {
        if (args.Code == Scancode.Escape && !DropDownList.IsOpen) { // an open list closes first
            args.StopImmediatePropagation(); // it can also be the key for the options
            CloseOverlay();
        }
    }

    private void OnEnterFrame() {
        if (_search.Text != _searched) {
            ApplyFilters();
        }
    }

    private DropDownList AddFilter(int index, string[] options) {
        var list = AddChild(new DropDownList(options, ListWidth, FilterHeight));
        list.X = Margin + SearchWidth + FilterGap + index * (ListWidth + FilterGap);
        list.Y = FilterY;
        list.AddEventListener(Event.Changed, ApplyFilters);
        return list;
    }

    private void ApplyFilters() {
        _searched = _search.Text;
        var words = _searched.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        _results = _items.Where(item => Types[_type.Index].Matches(item) && MatchesBag(item) && MatchesTier(item) && words.All(word => HasWord(item, word))).ToArray();

        var rows = (_results.Length + Columns - 1) / Columns;
        _noItems.Visible = rows == 0;
        _scrollbar.Visible = rows > Rows;
        _scrollbar.SetIndicatorSize(Rows, Math.Max(rows, Rows)); // back to the top
        UpdateRects();
        SetStatus(Help);
    }

    private bool MatchesBag(ItemDesc item) => _bag.Index == 0 || item.BagType == _bag.Index - 1;

    private bool MatchesTier(ItemDesc item) => _tier.Index switch {
        0 => true,
        1 => item.Tier == -1 && !item.IsSetPiece,
        2 => item.IsSetPiece,
        _ => item.Tier == _tier.Index - 3
    };

    private static bool HasWord(ItemDesc item, string word) =>
        item.DisplayName.Contains(word, StringComparison.OrdinalIgnoreCase) || item.ObjectId.Contains(word, StringComparison.OrdinalIgnoreCase);

    private static bool IsAbility(int slotType) =>
        !ItemConstants.IsWeapon(slotType) && slotType is not (ItemConstants.AllType or ItemConstants.LeatherType or ItemConstants.PlateType or ItemConstants.RobeType or ItemConstants.RingType or ItemConstants.PotionType);

    private static (string, Func<ItemDesc, bool>) OfType(string name, int slotType) => (name, item => item.SlotType == slotType);

    private void UpdateRects() {
        var rows = (_results.Length + Columns - 1) / Columns;
        var first = (int)MathF.Round(Math.Max(0, rows - Rows) * _scrollbar.Position) * Columns;
        for (var i = 0; i < _rects.Length; i++) {
            _rects[i].SetItem(first + i < _results.Length ? _results[first + i] : null);
        }

        UpdateTooltip(); // there can be another item under the mouse now
    }

    private void SetHovered(ItemRect rect) {
        _hovered?.SetOver(false);
        _hovered = rect;
        _hovered?.SetOver(true);
        UpdateTooltip();
    }

    private void UpdateTooltip() {
        if (_tooltip != null) {
            TooltipManager.RemoveTooltip(_tooltip);
            _tooltip = null;
        }

        if (_hovered?.Item != null) {
            TooltipManager.AddTooltip(_tooltip = new EquipmentToolTip(_hovered.Item, true));
        }
    }

    private void Request(ItemDesc item, bool drop) {
        if (item == null) {
            return;
        }

        var now = Main.GetTime();
        if (now < _nextCommand && HasCooldown) {
            SetStatus("Too fast, try again");
            return;
        }

        _nextCommand = now + CommandCooldown;
        var packet = PlayerText.CreatePacket();
        packet.Text = $"{(drop ? "/drop" : "/give")} {item.ObjectId}";
        Client.QueuePacket(packet);
        SetStatus($"{(drop ? "Dropping" : "Getting")} {item.DisplayName}"); // errors show up in the chat
    }

    private void SetStatus(string text) => _status.SetText($"{_results.Length} items  -  {text}");

    private sealed class ItemRect : Sprite {

        public const int Size = 50;

        private const uint BackgroundColor = 0x282828;
        private const uint BackgroundHoverColor = 0x565656;

        public ItemDesc Item { get; private set; }

        private readonly ObjectRect _icon;
        private readonly SimpleText _tierText;
        private bool _over;

        public ItemRect() {
            MouseChildren = false;
            Visible = false;
            _icon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("invisible", 0), Width = Size, Height = Size }));
            _tierText = AddChild(new SimpleText(new TextConfig {
                X = Size - 2, Y = Size, FontSize = 14, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 6), Anchor = UiAnchor.BottomRight
            }));
        }

        public void SetItem(ItemDesc item) {
            if (item == Item) {
                return;
            }

            Item = item;
            Visible = item != null;
            if (item == null) {
                return;
            }

            _icon.SetItem(item);
            _tierText.Visible = TierTag.IsShownFor(item);
            if (_tierText.Visible) {
                var (tag, color) = TierTag.Get(item);
                _tierText.SetText(tag);
                _tierText.SetColor(Color.RGB(color));
            }

            Draw();
        }

        public void SetOver(bool over) {
            _over = over;
            if (Item != null) {
                Draw();
            }
        }

        private void Draw() {
            var g = Graphics;
            g.Clear();
            g.SetOutline(1, Bags[Item.BagType >= 0 && Item.BagType < Bags.Length ? Item.BagType : 0].Color);
            g.BeginFill(_over ? BackgroundHoverColor : BackgroundColor);
            g.DrawRect(0, 0, Size, Size);
            g.EndFill();
        }
    }
}
