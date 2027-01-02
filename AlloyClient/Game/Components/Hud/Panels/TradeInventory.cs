using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries;
using AlloyClient.AssetLibraries.Properties;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Networking.Structs.DataObjects;

namespace AlloyClient.Game.Components.Hud.Panels;

public enum TradeMessage {
    ClickItems,
    NotEnoughSpace,
    Accepted,
    Waiting
}

/// <summary> What one of the players in a trade has. Dispatches <see cref="Event.Changed"/> when the items to trade are chosen here </summary>
public sealed class TradeInventory : Sprite {

    public const int InventoryWidth = Columns * SlotSize + (Columns - 1) * SlotGap;
    public const int InventoryHeight = SlotsY + 3 * (SlotSize + SlotGap);

    private const int Columns = 4;
    private const int SlotSize = 49;
    private const int SlotGap = 4;
    private const int SlotsY = 46;

    private static readonly CutEdges[] Cuts = [
        CutEdges.Left, CutEdges.None, CutEdges.None, CutEdges.Right,
        CutEdges.TopLeft, CutEdges.None, CutEdges.None, CutEdges.TopRight,
        CutEdges.BottomLeft, CutEdges.None, CutEdges.None, CutEdges.BottomRight
    ];

    public readonly bool[] Offer;

    public int IncludedCount => Offer.Count(i => i);

    public int EmptyCount => _tiles.Skip(Const.EquipmentSlots).Count(t => t.IsEmpty);

    private readonly ItemTile[] _tiles;
    private readonly SimpleText _name;
    private readonly SimpleText _tagline;

    public TradeInventory(string playerName, TradeItem[] items, bool canSelect) {
        _name = AddChild(CreateText(playerName, 0, 22, FontType.Bold));
        _tagline = AddChild(CreateText("", 25, 15, FontType.Normal));

        Offer = new bool[items.Length];
        _tiles = new ItemTile[items.Length];
        for (var i = 0; i < items.Length; i++) {
            var item = items[i];
            var slot = i;
            var tile = AddChild(new ItemTile(null, (byte)i, false, Cuts[i % Cuts.Length], false, i < Const.EquipmentSlots ? (byte)item.SlotType : (byte)0, SlotSize) { IsCompared = canSelect });
            tile.X = i % Columns * (SlotSize + SlotGap);
            tile.Y = SlotsY + i / Columns * (SlotSize + SlotGap);
            tile.SetItem(GetItem(item));
            tile.SetDim(!item.Tradeable);
            _tiles[i] = tile;
            SetIncluded(i, item.Included);
            if (canSelect && item.Tradeable) {
                tile.AddEventListener(MouseEvent.LeftDown, () => {
                    SetIncluded(slot, !Offer[slot]);
                    DispatchEvent(new Event(Event.Changed));
                });
            }
        }
    }

    private static SimpleText CreateText(string text, int y, int fontSize, FontType fontType) => new(new TextConfig {
        Text = text, Y = y, FontSize = fontSize, FontType = fontType, GlowStyle = new GlowStyle(Color.Black, 3)
    });

    private static ItemDesc GetItem(TradeItem item) {
        var desc = item.Item < 0 ? null : ObjectLibrary.GetItem((ushort)item.Item);
        return desc == null ? null : ItemData.Apply(desc, item.ItemData);
    }

    private void SetIncluded(int slot, bool isIncluded) {
        Offer[slot] = isIncluded;
        _tiles[slot].SetIncluded(isIncluded);
    }

    public void SetOffer(bool[] offer) {
        for (var i = 0; i < Offer.Length && i < offer.Length; i++) {
            SetIncluded(i, offer[i]);
        }
    }

    public void SetMessage(TradeMessage message) {
        var (text, color) = message switch {
            TradeMessage.NotEnoughSpace => ("Not enough space for trade!", 0xFF0000u),
            TradeMessage.Accepted => ("Trade accepted!", 0x89AB5Cu),
            TradeMessage.Waiting => ("Player is selecting items", 0xB3B3B3u),
            _ => ("Click items you want to trade", 0xB3B3B3u)
        };
        _tagline.SetText(text);
        _tagline.SetColor(Color.RGB(color));
        _name.SetColor(Color.RGB(color));
    }
}
