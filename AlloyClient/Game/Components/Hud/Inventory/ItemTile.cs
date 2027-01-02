using AlloyClient.Display;
using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui.Components.Tooltips;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Utils;
using AlloyClient.Ui;

namespace AlloyClient.Game.Components.Hud.Inventory;

public sealed class ItemTile : Sprite {

    private const double GuessTime = 1000;
    private const uint IncludedColor = 0xFFCD57;

    private static readonly ColorTransform DimColor = new(0.4f, 0.4f, 0.4f, 1f);

    private static double _rejectedAt;

    private static readonly ItemTile[] PlayerTiles = new ItemTile[Const.EquipmentSlots + Const.InventorySlots * 2];

    public int Size = 50;

    public readonly byte SlotId;

    public readonly byte SlotType;

    public readonly bool Interactive;

    public readonly bool OneWay;

    public readonly Entity Owner;

    /// <summary>
    /// If the item is compared with the class and equipment of our player, here and in its tooltip.
    /// Never for what other players have, or for tiles without an owner unless it's set
    /// </summary>
    public bool IsCompared { get => field || Owner != null && (Owner is not Player || Owner == Map.LocalPlayer); init; }

    public ItemDesc ItemDesc;

    public bool IsEmpty => (ItemDesc?.ObjectType ?? 0) == 0;

    private ItemDesc _serverItem; // what the server last sent for this slot
    private double _guessedAt; // when ItemDesc was changed without the server confirming it yet

    private readonly ObjectRect _sprite;
    private readonly SimpleText _tierText;
    private readonly SimpleText _dosesText;

    private EquipmentToolTip _tooltip;

    private Vector2i _dragStart;
    private bool _checkForDrag;
    private bool _dragging;
    private uint _bgColor;

    private readonly Timer _doubleTimer = new Timer(250, 1);
    private bool _pendingDouble;

    private readonly CutEdgeRect _background;
    private readonly ObjectRect _slotDetail;
    private readonly SimpleText _slotId;

    public ItemTile(Entity owner, byte slotId, bool interactive, CutEdges cut, bool oneWay, byte slotType = 0, int tileSize = 50, uint bgcolor = 0x545454) {
        Size = tileSize;
        Owner = owner;
        SlotId = slotId;
        SlotType = slotType;
        Interactive = interactive;
        OneWay = oneWay;
        _bgColor = bgcolor;

        _doubleTimer.AddEventListener(TimerEvent.TimerComplete, OnSingleClick);

        _background = new CutEdgeRect(new CutEdgeConfig {Width = Size, Height = Size, CutX = 4, CutY = 4, Cuts = cut, Color = Color.RGB(_bgColor)});
        AddChild(_background);

        _slotDetail = new ObjectRect(new ObjectRectConfig {Texture = TextureHelper.FromGameAtlas(0x0096), Width = Size, Height = Size, OutlineEnabled = false, GlowEnabled = false});
        _slotDetail.Visible = false;
        _slotDetail.ColorTransformation = new ColorTransform(0, 0, 0, 1, 54, 54, 54, 0);
        _slotDetail.SetOutline(Color.Transparent);
        AddChild(_slotDetail);

        if (SlotType != 0) {
            _slotDetail.SetTexture(ItemConstants.GetSlot(SlotType));
            _slotDetail.Visible = true;
        }

        _slotId = new SimpleText(new TextConfig {Text = "", X = Size / 2, Y = Size / 2, FontSize = 32, FontType = FontType.Bold, Color = Color.RGB(0x363636), Anchor = UiAnchor.Middle});
        _slotId.Visible = false;
        AddChild(_slotId);

        if (Owner is Player && SlotType == 0) {
            _slotId.Visible = true;
        }

        _sprite = new ObjectRect(new ObjectRectConfig {Texture = TextureHelper.FromGameAtlas(0x0096), Width = Size, Height = Size});
        AddChild(_sprite);

        _tierText = new SimpleText(new TextConfig {FontSize = 16, FontType = FontType.Bold, Text = "", GlowStyle = new GlowStyle(Color.Black, 6)});
        _tierText.Visible = false;
        _tierText.Anchor = UiAnchor.BottomRight;
        _tierText.X = Size - 2;
        _tierText.Y = Size;
        AddChild(_tierText);

        _dosesText = new SimpleText(new TextConfig {FontSize = 16, FontType = FontType.Bold, Text = "", GlowStyle = new GlowStyle(Color.Black, 6)});
        _dosesText.Visible = false;
        _dosesText.X = 3;
        _dosesText.Y = 1;
        AddChild(_dosesText);

        if (Owner != null) {
            _serverItem = Owner.Equipment[SlotId];
            SetItem(_serverItem);
            if (Owner == Map.LocalPlayer) PlayerTiles[SlotId] = this;
        }

        _sprite.MouseEnabled = true;

        if (Interactive) {
            _sprite.AddEventListener(MouseEvent.LeftDown, OnMouseDown);
            _sprite.AddEventListener(MouseEvent.LeftUp, OnMouseUp);
        }

        _sprite.AddEventListener(MouseEvent.MouseOver, OnMouseOver);
        _sprite.AddEventListener(MouseEvent.MouseOut, OnMouseOut);
    }
    
    public static void RejectGuesses() => _rejectedAt = Main.GameTime.TotalMs;
    
    public void Refresh() {
        if (_dragging) return;

        var item = Owner.Equipment[SlotId];
        var isGuess = _guessedAt > _rejectedAt && Main.GameTime.TotalMs - _guessedAt < GuessTime;
        if (isGuess && item == _serverItem) return;

        _serverItem = item;
        _guessedAt = 0;
        if (item != ItemDesc) SetItem(item);
    }

    private void ShowGuess(ItemDesc itemDesc) {
        _serverItem = Owner.Equipment[SlotId];
        _guessedAt = Main.GameTime.TotalMs;
        SetItem(itemDesc);
    }

    public void SetItem(ItemDesc itemDesc) {
        ItemDesc = itemDesc;
        if (ItemDesc != null && ItemDesc.ObjectType > 0) {
            _sprite.SetItem(ItemDesc);
            _background.SetColor(GetBackgroundColor());
            _slotDetail.Visible = false;
            _slotId.Visible = false;
            if (_tooltip != null) ShowTooltip(); // the mouse is still over this slot
        } else {
            _sprite.SetTexture(TextureHelper.FromGameAtlas(0x0096));
            _background.SetColor(Color.RGB(_bgColor));
            if (SlotType != 0) _slotDetail.Visible = true;
            if (Owner is Player && SlotType == 0) _slotId.Visible = true;
            HideTooltip();
        }

        UpdateTierTag();
        UpdateDoses();
    }

    public void SetTileNumber(int slot) {
        _slotId.SetText($"{slot}");
    }

    /// <summary> For the items that are part of a trade </summary>
    public void SetIncluded(bool isIncluded) => _background.SetColor(isIncluded ? Color.RGB(IncludedColor) : GetBackgroundColor());

    private Color GetBackgroundColor() => Color.RGB(IsEmpty || !IsCompared || IsUsableByPlayer(ItemDesc) ? _bgColor : 0x5C1D1Du);

    public void SetDim(bool isDim) {
        _sprite.ColorTransformation = isDim ? DimColor : Transforms.Default;
    }

    private void UpdateTierTag() {
        if (ItemDesc == null || !TierTag.IsShownFor(ItemDesc)) {
            _tierText.Visible = false;
            return;
        }

        var (tag, color) = TierTag.Get(ItemDesc);
        _tierText.SetText(tag);
        _tierText.SetColor(Color.RGB(color));
        _tierText.Visible = true;
    }

    private void UpdateDoses() {
        _dosesText.Visible = ItemDesc is { Doses: > 0 };
        if (_dosesText.Visible) _dosesText.SetText($"{ItemDesc.Doses}");
    }

    private void OnMouseOver() {
        if (ItemDesc == null || _dragging) return;
        ShowTooltip();
    }

    private void ShowTooltip() {
        _tooltip = new EquipmentToolTip(ItemDesc, IsCompared, Owner, SlotId);
        TooltipManager.AddTooltip(_tooltip);
    }

    private void HideTooltip() {
        if (_tooltip == null) return;
        TooltipManager.RemoveTooltip(_tooltip);
        _tooltip = null;
    }

    private void OnMouseOut() {
        if (ItemDesc == null || _tooltip == null || _dragging) return;
        HideTooltip();
        _pendingDouble = false;
    }

    private void OnMouseDown(MouseEvent args) {
        if (ItemDesc == null) return;

        _dragStart = GetRelativeMousePosition();
        if (_checkForDrag) return;

        _checkForDrag = true;
        _sprite.AddEventListener(MouseEvent.LeftUp, CancelDragCheck);
        AddEventListener(Event.EnterFrame, OnFrameEnter); // only while it's needed, slots of closed bags would never stop getting it
    }

    private void OnMouseUp(MouseEvent args) {
        if (_dragging || ItemDesc == null) return;

        if (args.ShiftKey) {
            _pendingDouble = false;

            Consume();
            return;
        }

        if (args.CtrlKey) {
            _pendingDouble = false;
            MoveToOtherTab();
            return;
        }

        if (_pendingDouble) {
            _pendingDouble = false;
            _doubleTimer.Stop();
            TakeOrUse();
            return;
        }

        _pendingDouble = true;
        _doubleTimer.Reset();
        _doubleTimer.Start();
    }

    private void OnSingleClick() {
        _doubleTimer.Stop();
        _pendingDouble = false;
    }

    private void CancelDragCheck() {
        _checkForDrag = false;
        _sprite.RemoveEventListener(MouseEvent.LeftUp, CancelDragCheck);
        RemoveEventListener(Event.EnterFrame, OnFrameEnter);
    }

    private void OnFrameEnter() {
        if (Stage == null) { // the bag can disappear while the mouse button is down
            CancelDragCheck();
            return;
        }

        var delta = GetRelativeMousePosition() - _dragStart;
        var dist = MathF.Sqrt(delta.X * delta.X + delta.Y * delta.Y);

        if (dist > 3) {
            _pendingDouble = false;
            CancelDragCheck();
            if (ItemDesc != null) OnBeginDrag();
        }
    }

    private void OnBeginDrag() {
        TakeOut();
        _sprite.AddEventListener(MouseEvent.LeftUp, OnEndDrag);
        _sprite.StartDrag(new Vector2i(Size / 2, Size / 2), false); // held by its center, has to be on the stage already
    }

    private void OnEndDrag(MouseEvent args) {
        _sprite.RemoveEventListener(MouseEvent.LeftUp, OnEndDrag);
        _sprite.StopDrag();
        if (PutBack()) {
            HandleDropTarget();
        }
    }

    private void TakeOut() {
        _dragging = true;

        if (SlotType != 0)
            _slotDetail.Visible = true;

        if (Owner is Player && SlotType == 0)
            _slotId.Visible = true;

        HideTooltip();

        RemoveChild(_sprite);
        RemoveChild(_tierText);
        RemoveChild(_dosesText);
        
        _sprite.Scale = Stage.ScreenScale;
        GameScreen.GameSprite.AddChild(_sprite);
    }

    // False if the slot changed in the meantime
    private bool PutBack() {
        _dragging = false;
        _sprite.Scale = Vector2.One;
        _sprite.X = _sprite.Y = 0;
        AddChild(_sprite);
        AddChild(_tierText);
        AddChild(_dosesText);

        SetItem(ItemDesc);

        var item = Owner.Equipment[SlotId];
        return item == _serverItem || item == ItemDesc;
    }

    private void HandleDropTarget() {
        var list = new[] {typeof(ItemTile), typeof(InventoryGrid), typeof(HudView), typeof(GameScreen)};

        var target = _sprite.DropTarget.GetTypeFromList(list);

        switch (target) {
            case ItemTile tile:
                SwapWith(tile);
                break;
            case InventoryGrid grid: // between its slots
                if (!grid.Has(this) && grid.FindEmptyTile() is { } empty) {
                    SwapWith(empty);
                }
                break;
            case GameScreen:
                Drop();
                break;
        }
    }

    private void SwapWith(ItemTile tile) {
        if (tile == this || !tile.Interactive) return;
        if (tile.OneWay) return;
        if (!CanSwapItems(this, tile)) return;

        ItemUse.Swap(Owner, SlotId, tile.Owner, tile.SlotId);
        if (ItemDesc.CanStackOn(tile.ItemDesc)) return; // the server says how many doses each one ends up with

        var item = tile.ItemDesc;
        tile.ShowGuess(ItemDesc);
        ShowGuess(item);
    }

    // From the inventory to the first free slot of the backpack, or the other way around
    private void MoveToOtherTab() {
        if (!Settings.InventorySwap || !Interactive || Owner != Map.LocalPlayer || !Map.LocalPlayer.HasBackPack || SlotId < Const.EquipmentSlots) {
            return;
        }

        const int backpackStart = Const.EquipmentSlots + Const.InventorySlots;
        var start = SlotId < backpackStart ? backpackStart : Const.EquipmentSlots;
        for (var slot = start; slot < start + Const.InventorySlots; slot++) {
            if (PlayerTiles[slot] is { IsEmpty: true } tile) {
                SwapWith(tile);
                return;
            }
        }
    }

    public static void UseSlot(int index) {
        var slot = Const.EquipmentSlots + index + (TabStrip.IsBackpackOpen ? Const.InventorySlots : 0);
        PlayerTiles[slot].EquipOrUse();
    }

    private void TakeOrUse() {
        if (IsEmpty || _dragging) return;

        if (Owner == Map.LocalPlayer) {
            EquipOrUse();
        } else if (ItemUse.Take(Map.LocalPlayer, Owner, SlotId, OneWay, out var left)) {
            ShowGuess(left);
        }
    }

    private void EquipOrUse() {
        if (IsEmpty || _dragging) return;

        var slot = Map.LocalPlayer.Properties.SlotTypes.IndexOf(ItemDesc.SlotType, 0, Const.EquipmentSlots);
        if (slot != -1 && Owner == Map.LocalPlayer) {
            SwapWith(PlayerTiles[slot]);
        } else {
            Consume();
        }
    }

    private void Consume() {
        if (!ItemDesc.TypeOfConsumable) {
            Audio.PlayEffect("error");
            return;
        }

        ItemUse.Use(Owner.ObjectId, SlotId, Owner.Position);
        Audio.PlayEffect("use_potion");
        if (ItemDesc.Consumable && ItemDesc.Doses <= 1) ShowGuess(null); // or there are doses left
    }

    private void Drop() {
        if (Owner != Map.LocalPlayer) return; // only your own items, not from a chest or bag

        // Goes in the container that's open, a new bag is only for when it doesn't fit
        if (ContainerPanel.FindTileFor(ItemDesc) is { } tile) {
            SwapWith(tile);
            return;
        }

        var drop = InvDrop.CreatePacket();
        drop.SlotObject = new ObjectSlot {
            ObjectId = Owner.ObjectId,
            SlotId = SlotId
        };

        Client.QueuePacket(drop);

        ShowGuess(null);
    }

    private static bool CanSwapItems(ItemTile source, ItemTile target) {
        return source.CanHoldItem(target.ItemDesc) && target.CanHoldItem(source.ItemDesc);
    }

    private bool CanHoldItem(ItemDesc itemDesc) {
        return (itemDesc?.ObjectType ?? 0) == 0 || SlotType == 0 || SlotType == itemDesc.SlotType;
    }

    private static bool IsUsableByPlayer(ItemDesc itemDesc) => Map.LocalPlayer == null || itemDesc.ObjectType != 0 && ItemUse.IsUsableBy(Map.LocalPlayer, itemDesc);
}