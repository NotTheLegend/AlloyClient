namespace AlloyClient.Ui.MapEditor.Tools;

public sealed class PencilTool(Editor editor) : StrokeTool(editor) {

    public override ToolId Id => ToolId.Pencil;
    public override ToolPreview Preview => ToolPreview.Brush;

    protected override MapTileData Change(in MapTileData tile) => Brush.Paint(tile);
}
