namespace AlloyClient.Ui.MapEditor.Tools;

/// <summary> Doesn't do anything yet, it didn't in realm-studio either </summary>
public sealed class LineTool(Editor editor) : Tool(editor) {

    public override ToolId Id => ToolId.Line;
}
