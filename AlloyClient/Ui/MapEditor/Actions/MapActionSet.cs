using System.Linq;

namespace AlloyClient.Ui.MapEditor.Actions;

/// <summary> More than one that are undone together </summary>
public sealed class MapActionSet(params MapAction[] actions) : MapAction {

    public override int Size => actions.Sum(action => action.Size);

    public override void Undo(MapModel map) {
        for (var i = actions.Length - 1; i >= 0; i--) {
            actions[i].Undo(map);
        }
    }

    public override void Redo(MapModel map) {
        foreach (var action in actions) {
            action.Redo(map);
        }
    }
}
