namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> For the names of objects </summary>
public sealed class EditTool(Editor editor) : Tool(editor) {

    public override ToolId Id => ToolId.Edit;

    public override void Release(Vector2i tile, bool dragged) {
        if (Map.CanEdit(tile) && Map[tile].Has(DrawType.Objects)) {
            Editor.EditName(tile);
        }
    }
}
