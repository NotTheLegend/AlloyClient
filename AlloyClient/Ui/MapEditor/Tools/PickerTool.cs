namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> Continues with whatever is on the tile </summary>
public sealed class PickerTool(Editor editor) : Tool(editor) {

    private static readonly DrawType[] Types = [DrawType.Ground, DrawType.Objects, DrawType.Regions];

    public override ToolId Id => ToolId.Picker;

    public override void Release(Vector2i tile, bool dragged) {
        if (!Map.Contains(tile)) {
            return;
        }

        foreach (var type in Types) {
            if (Map[tile].Has(type)) {
                Brush.SetElement(type, Map[tile].Get(type));
            }
        }
    }
}
