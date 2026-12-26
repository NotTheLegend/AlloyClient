using System.Linq;
using AlloyClient.Assets.XmlStructs;
using AlloyClient.Display;
using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Networking.Structs.DataObjects;
using AlloyClient.Ui.Components.Tooltips;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Utils;
using AlloyClient.Ui;

namespace AlloyClient.Game.Components.Hud.Inventory;

public sealed class ItemTile : Sprite {

    private const double GuessTime = 1000;

    private const int CarryOffset = 8; // so the item below is still visible

    private static double _rejectedAt;

    private static readonly ItemTile[] PlayerTiles = new ItemTile[Const.EquipmentSlots + Const.InventorySlots * 2];

    private static ItemTile _carried; // picked up with a controller, the item is shown at the focus

    public static bool IsCarrying => _carried != null;

    public int Size = 50;

    public readonly byte SlotId;

    public readonly byte SlotType;

    public readonly bool Interactive;

    public readonly bool OneWay;

    public readonly Entity Owner;

    public ItemDesc ItemDesc;

    private bool IsEmpty => (ItemDesc?.ObjectType ?? 0) == 0;

    private ItemDesc _serverItem; // what the server last sent for this slot
    private double _guessedAt; // when ItemDesc was changed without the server confirming it yet

    private readonly ObjectRect _sprite;
    private readonly SimpleText _tierText;

    private EquipmentToolTip _tooltip;
    private ItemDesc _focusedItem; // the tooltip is shown for it because of the focus, not the mouse

    private Vector2i _dragStart;
    private bool _checkForDrag;
    private bool _dragging;
    private uint _bgColor;

    private readonly Timer _doubleTimer = new Timer(250, 1);
    private bool _pendingDouble;

    private readonly CutEdgeRect _background;
    private readonly ObjectRect _slotDetail;
    private readonly SimpleText _slotId;
    private readonly SimpleText _buttonName;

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

        _buttonName = AddChild(new SimpleText(new TextConfig {X = 2, Y = 1, FontSize = 12, FontType = FontType.Bold, Text = "", GlowStyle = new GlowStyle(Color.Black, 6)}));

        if (Owner != null) {
            _serverItem = Owner.Equipment[SlotId];
            SetItem(_serverItem);
            if (Owner == Map.LocalPlayer) PlayerTiles[SlotId] = this;
        }

        _sprite.MouseEnabled = true;

        if (Interactive) {
            TabEnabled = true;
            AddEventListener(MouseEvent.LeftClick, OnFocusClick);
            AddEventListener(FocusEvent.FocusOut, UpdateFocusTooltip);
            _sprite.AddEventListener(MouseEvent.LeftDown, OnMouseDown);
            _sprite.AddEventListener(MouseEvent.LeftUp, OnMouseUp);
            AddEventListener(Event.EnterFrame, OnFrameEnter);
        }

        _sprite.AddEventListener(MouseEvent.MouseOver, OnMouseOver);
        _sprite.AddEventListener(MouseEvent.MouseOut, OnMouseOut);
    }
    
    public static void RejectGuesses() => _rejectedAt = Main.GameTime.TotalMs;
    
    public void Refresh() {
        UpdateFocusTooltip();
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
            _sprite.SetTexture(TextureHelper.FromGameAtlas(ItemDesc.ObjectType));
            _background.SetColor(Color.RGB(IsUsableByPlayer(ItemDesc) ? _bgColor : 0x5C1D1Du));
            _slotDetail.Visible = false;
            _slotId.Visible = false;
        } else {
            _sprite.SetTexture(TextureHelper.FromGameAtlas(0x0096));
            _background.SetColor(Color.RGB(_bgColor));
            if (SlotType != 0) _slotDetail.Visible = true;
            if (Owner is Player && SlotType == 0) _slotId.Visible = true;
            if (_tooltip != null) TooltipManager.RemoveTooltip(_tooltip);
        }

        UpdateTierTag();
    }

    public void SetTileNumber(int slot) {
        _slotId.SetText($"{slot}");
    }

    public void SetButtonName(string name) => _buttonName.SetText(name);

    public void SetDim(bool isDim) {
        _sprite.ColorTransformation = isDim ? Transforms.Dark : Transforms.Default;
    }

    private void UpdateTierTag() {
        if (ItemDesc == null || ItemDesc.Consumable || ItemDesc.SlotType == 10) {
            _tierText.Visible = false;
            return;
        }

        var color = 0xFFFFFFu;
        var tag = $"T{ItemDesc.Tier}";

        if (ItemDesc.Tier == -1) {
            color = 0x8A2BE2;
            tag = "UT";
        }

        //todo: item set
        /*if (Item.Set) {
            color = 0xFF9900;
            tag = "ST";
        }*/


        _tierText.SetText(tag);
        _tierText.SetColor(Color.RGB(color));
        _tierText.Visible = true;
    }

    private void OnMouseOver() {
        if (ItemDesc == null || _dragging) return;
        _tooltip = new EquipmentToolTip(ItemDesc);
        TooltipManager.AddTooltip(_tooltip);
    }

    private void OnMouseOut() {
        if (ItemDesc == null || _tooltip == null || _dragging) return;
        TooltipManager.RemoveTooltip(_tooltip);
        _tooltip = null;
        _pendingDouble = false;
    }

    private void UpdateFocusTooltip() {
        var item = Stage?.Focus == this && Stage.IsFocusVisible && !IsCarrying ? ItemDesc : null;
        if (item == _focusedItem) return;

        _focusedItem = item;
        TooltipManager.RemoveTooltip(_tooltip);
        if (item != null) {
            _tooltip = new EquipmentToolTip(item);
            TooltipManager.AddTooltip(_tooltip, Parent); // beside the grid, or it would cover the other slots
        }
    }

    private void OnMouseDown(MouseEvent args) {
        if (ItemDesc == null) return;

        _dragStart = GetRelativeMousePosition();
        _checkForDrag = true;
        _sprite.AddEventListener(MouseEvent.LeftUp, CancelDragCheck);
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
            // todo: swap to backpack
            return;
        }

        if (_pendingDouble) {
            _pendingDouble = false;
            _doubleTimer.Stop();
            TakeOrUse();
            TooltipManager.RemoveTooltip(_tooltip);
            OnMouseOver(); // for the item that's here now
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
    }

    private void OnFrameEnter() {
        if (!_checkForDrag) return;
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
        _sprite.StartDrag(false); // has to be on the stage already
    }

    private void OnEndDrag(MouseEvent args) {
        _sprite.RemoveEventListener(MouseEvent.LeftUp, OnEndDrag);
        _sprite.StopDrag();
        if (PutBack()) {
            HandleDropTarget();
        }
    }

    private void OnFocusClick() {
        if (!Stage.IsFocusVisible) return; // the mouse drags

        var source = _carried;
        if (source != null) {
            _carried = null;
            if (source.PutBack()) source.SwapWith(this);
        } else if (ItemDesc != null) {
            _carried = this;
            TakeOut();
        }
    }

    public static void UpdateCarried(Stage stage) {
        if (_carried == null) return;

        if (_carried.Stage == null || stage.Modal != null || stage.Focus == null || !stage.IsFocusVisible) {
            StopCarrying();
            return;
        }

        var position = stage.Focus.GetBounds(null).Min;
        _carried._sprite.X = position.X - (int)(CarryOffset * stage.ScreenScale.X);
        _carried._sprite.Y = position.Y - (int)(CarryOffset * stage.ScreenScale.Y);
    }

    public static void StopCarrying() {
        _carried?.PutBack();
        _carried = null;
    }

    public static void DropCarried() {
        var source = _carried;
        _carried = null;
        if (source != null && source.PutBack()) source.Drop();
    }

    private void TakeOut() {
        _dragging = true;

        if (SlotType != 0)
            _slotDetail.Visible = true;

        if (Owner is Player && SlotType == 0)
            _slotId.Visible = true;

        TooltipManager.RemoveTooltip(_tooltip);

        RemoveChild(_sprite);
        RemoveChild(_tierText);
        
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
            case InventoryGrid grid:
                break; // add to first free slot
            case GameScreen:
                Drop();
                break;
        }
    }

    private void SwapWith(ItemTile tile) {
        Console.WriteLine($"{!tile.Interactive} {tile.OneWay} {!CanSwapItems(this, tile)}");
        if (tile == this || !tile.Interactive) return;
        if (tile.OneWay) return;
        if (!CanSwapItems(this, tile)) return;

        SendSwap(tile.Owner, tile.SlotId);

        var item = tile.ItemDesc;
        tile.ShowGuess(ItemDesc);
        ShowGuess(item);
    }

    private void SendSwap(Entity target, byte targetSlot) {
        var swap = InvSwap.CreatePacket();

        swap.SlotObj1 = new ObjectSlot {
            ObjectId = Owner.ObjectId,
            SlotId = SlotId
        };
        swap.SlotObj2 = new ObjectSlot {
            ObjectId = target.ObjectId,
            SlotId = targetSlot
        };
        Client.QueuePacket(swap);
    }

    public static void UseSlot(int index) {
        var slot = Const.EquipmentSlots + index + (TabStrip.IsBackpackOpen ? Const.InventorySlots : 0);
        PlayerTiles[slot].EquipOrUse();
    }

    public void TakeOrUse() {
        if (IsEmpty || _dragging) return;

        var freeTile = Owner == Map.LocalPlayer ? null : FindFreeTile();
        if (ItemDesc.ObjectType == Const.HealthPotion && Map.LocalPlayer.HealthStackCount < Const.MaxPotions) {
            Stack(Const.HealthPotionSlot);
        } else if (ItemDesc.ObjectType == Const.MagicPotion && Map.LocalPlayer.MagicStackCount < Const.MaxPotions) {
            Stack(Const.MagicPotionSlot);
        } else if (freeTile != null) {
            SwapWith(freeTile);
        } else {
            EquipOrUse();
        }
    }

    private void Stack(byte potionSlot) {
        SendSwap(Map.LocalPlayer, potionSlot);
        ShowGuess(null);
    }

    private static ItemTile FindFreeTile() {
        var end = Map.LocalPlayer.HasBackPack ? PlayerTiles.Length : Const.EquipmentSlots + Const.InventorySlots;
        return PlayerTiles[Const.EquipmentSlots..end].FirstOrDefault(tile => tile.IsEmpty);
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
        if (!ItemDesc.TypeOfConsumable) return;

        SendUseItem(Owner, SlotId);
        if (ItemDesc.Consumable) ShowGuess(null);
    }

    private void Drop() {
        if (Owner != Map.LocalPlayer) return; // only your own items, not from a chest or bag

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

    private static bool IsUsableByPlayer(ItemDesc itemDesc) {
        if (Map.LocalPlayer == null || itemDesc == null) return true;
        if (itemDesc.ObjectType == 0) return false;

        var slotType = itemDesc.SlotType;

        if (slotType == ItemConstants.PotionType)
            return true;

        var slots = Map.LocalPlayer.Properties.SlotTypes;
        for (var i = 0; i < slots.Count; i++) {
            if (slots[i] == slotType)
                return true;
        }

        return false;
    }

    public static void SendUseItem(Entity owner, byte slotId) {
        var packet = UseItem.CreatePacket();

        packet.Time = (int) Map.LastGameTime.TotalMs;
        packet.SlotObject.ObjectId = owner.ObjectId;
        packet.SlotObject.SlotId = slotId;
        packet.ItemUsePos.X = owner.Position.X;
        packet.ItemUsePos.Y = owner.Position.Y;
        packet.UseType = (byte) UseType.START_USE;

        Client.QueuePacket(packet);
    }
}