using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Game.Components.Hud.Panels;

public class ContainerPanel : Panel {

    private static ContainerPanel _open;

    private readonly Entity _container;
    private readonly bool _oneWay;
    private readonly InventoryGrid _grid;

    public ContainerPanel(Entity entity, bool oneWay) {
        _grid = AddChild(new InventoryGrid(entity, 0, oneWay, false));
        _container = entity;
        _oneWay = oneWay;

        AddEventListener(Event.AddedToStage, () => _open = this);
        AddEventListener(Event.RemovedFromStage, () => {
            if (_open == this) {
                _open = null;
            }
        });
    }

    /// <summary> Returns null when no container is open, when it's full or when the item can't be left in it </summary>
    public static ItemTile FindTileFor(ItemDesc item) => _open is { Visible: true } && _open.CanLeave(item) ? _open._grid.FindEmptyTile() : null;

    // Same as the server's rules: soulbound items can't be left where others can take them
    private bool CanLeave(ItemDesc item) {
        if (_oneWay) {
            return false;
        }

        return _container.OwnerAccountId == -1 ? !item.Soulbound : _container.OwnerAccountId == Map.LocalPlayer.AccountId;
    }

    public override void Update() => _grid.Update();
    
}