namespace AlloyClient.Ui.MapEditor.Actions;

public sealed class MapSelectAction(TileRect? before, TileRect? after) : MapAction {

    public override void Undo(MapModel map) => map.Selection = before;

    public override void Redo(MapModel map) => map.Selection = after;
}
