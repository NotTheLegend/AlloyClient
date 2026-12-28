namespace AlloyClient.Ui.MapEditor.Actions;

/// <summary> Something that can be undone. It already happened when it's recorded </summary>
public abstract class MapAction {

    /// <summary> How many tiles it remembers </summary>
    public virtual int Size => 0;

    public abstract void Undo(MapModel map);

    public abstract void Redo(MapModel map);
}
