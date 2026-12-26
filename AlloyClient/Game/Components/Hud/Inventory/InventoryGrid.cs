using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Components.Options;
using AlloyClient.Game.Components.Options.Ui;
using AlloyClient.Game.Objects;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Inventory;

public sealed class InventoryGrid : Sprite {

    public const int BackgroundWidth = 223;
    public const int BackgroundHeight = 148;

    private const int NumSlots = 8;

    private static readonly CutEdges[] Cuts = [CutEdges.TopLeft, CutEdges.None, CutEdges.None, CutEdges.TopRight, CutEdges.BottomLeft, CutEdges.None, CutEdges.None, CutEdges.BottomRight];
    private readonly ItemTile[] _tiles = new ItemTile[NumSlots];

    private readonly bool _interactive;

    private bool _backpack;


    public InventoryGrid(Entity owner, int offset, bool oneWay = false, bool isBackpack = false) {
        _backpack = isBackpack;
        _interactive = owner == Map.LocalPlayer || owner.Properties.Container;

        if (owner == Map.LocalPlayer)
        {
            var bg = new CutEdgeRect(new CutEdgeConfig { Width = BackgroundWidth, Height = BackgroundHeight, CutX = 6, CutY = 6, Cuts = CutEdges.All, Color = Color.RGB(0x242222) });
            AddChild(bg);
        }

        for (var i = 0; i < NumSlots; i++)
        {
            var slot = new ItemTile(owner, (byte)(i + offset), _interactive, Cuts[i], oneWay, tileSize: 48);
            slot.SetTileNumber(i + 1);
            slot.X = i % 4 * (48 + 5) + 8;
            slot.Y = i / 4 * (48 + 5) + 8;
            AddChild(slot);
            _tiles[i] = slot;
        }
    }
    
    // Only shows the items
    public InventoryGrid(ItemDesc[] items) {
        for (var i = 0; i < NumSlots; i++) {
            var slot = new ItemTile(null, (byte)i, false, Cuts[i], false, tileSize: 48);
            slot.X = i % 4 * (48 + 5);
            slot.Y = i / 4 * (48 + 5);
            slot.SetItem(items[i]);
            AddChild(slot);
            _tiles[i] = slot;
        }
    }
    
    public void ShowQuickActions(bool isShown) {
        foreach (var tile in _tiles) {
            tile.SetButtonName("");
        }

        if (!isShown) {
            return;
        }

        foreach (var button in OptionTabs.QuickActionButtons) {
            var slot = Array.IndexOf(Settings.InventoryKeys, Settings.GetQuickAction(button).Input);
            if (slot != -1) {
                _tiles[slot].SetButtonName(ControllerNames.Get(button, Stage.Controller.Type));
            }
        }
    }

    public void Update() {
        foreach (var tile in _tiles)
            tile.Refresh();
    }
}