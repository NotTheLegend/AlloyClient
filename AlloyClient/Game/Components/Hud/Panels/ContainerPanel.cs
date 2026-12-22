using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;

namespace AlloyClient.Game.Components.Hud.Panels;

public class ContainerPanel : Panel {

    private readonly InventoryGrid _grid;

    public ContainerPanel(Entity entity, bool oneWay) {
        _grid = AddChild(new InventoryGrid(entity, 0, oneWay, false));
    }

    public override void Update() => _grid.Update();
    
}