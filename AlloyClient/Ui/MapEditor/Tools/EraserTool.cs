using AlloyClient.Ui.MapEditor.Actions;

namespace AlloyClient.Ui.MapEditor.Tools;

public sealed class EraserTool(Editor editor) : StrokeTool(editor) {

    public override ToolId Id => ToolId.Eraser;
    public override ToolPreview Preview => ToolPreview.Eraser;

    protected override MapTileData Change(in MapTileData tile) => tile.Without(Brush.DrawType);

    /// <summary> Only what the brush can draw right now </summary>
    public static void EraseSelection(MapModel map, DrawType type) {
        if (map.Selection is not { } area) {
            return;
        }

        var edit = new MapEditAction();
        for (var y = area.Y; y < area.Bottom; y++) {
            for (var x = area.X; x < area.Right; x++) {
                var index = map.GetIndex(new Vector2i(x, y));
                edit.Set(map, index, map[index].Without(type));
            }
        }

        map.History.Record(edit);
    }
}
