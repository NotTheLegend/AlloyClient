using System.Collections.Generic;

namespace AlloyClient.Ui.MapEditor.Tools;

public enum ToolId {
    Select,
    Pencil,
    Eraser,
    Picker,
    Bucket,
    Line,
    Shape,
    Edit
}

public enum ToolPreview {
    Outline, // only shows which tile the mouse is on
    Brush, // what it's going to look like
    Eraser
}

/// <summary> What happens when the map is clicked. Every press has a release, even if the mouse left the map </summary>
public abstract class Tool(Editor editor) {

    protected readonly Editor Editor = editor;
    protected MapModel Map => Editor.Map;
    protected Brush Brush => Editor.Brush;

    public abstract ToolId Id { get; }

    /// <summary> Whether its size can be changed with the mouse wheel </summary>
    public virtual bool HasSize => false;

    public virtual ToolPreview Preview => ToolPreview.Outline;

    public virtual void AddPreviewTiles(Vector2i tile, List<Vector2i> tiles) => tiles.Add(tile);

    public virtual void Press(Vector2i tile) { }

    /// <summary> Whether <see cref="Drag"/> also gets the tiles that the mouse went over between two frames </summary>
    public virtual bool NeedsEveryTile => false;

    /// <summary> When the mouse gets to another tile while it's pressed. Can be outside of the map </summary>
    public virtual void Drag(Vector2i tile) { }

    /// <param name="tile"> The last one </param>
    /// <param name="dragged"> Whether it wasn't always the same tile </param>
    public virtual void Release(Vector2i tile, bool dragged) { }
}
