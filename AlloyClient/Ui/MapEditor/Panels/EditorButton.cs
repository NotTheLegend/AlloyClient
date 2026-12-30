using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Ui.MapEditor.Panels;

public sealed class EditorButton : Container {

    private const int PaddingX = 5;
    private const int PaddingY = 2;
    private const int TooltipWidth = 240;

    public EditorButton(string text, Action onClick, float fontSize = 10, uint color = EditorStyle.ButtonColor, string title = null, string description = "") {
        MouseChildren = false;

        var label = EditorStyle.CreateText(text, fontSize, color, true);
        label.X = PaddingX;
        label.Y = PaddingY;
        var background = AddChild(EditorStyle.CreateSlice(EditorStyle.ButtonBackground, label.Width + PaddingX * 2, label.Height + PaddingY * 2 + 1));
        AddChild(label);

        EditorStyle.AddHover(this, background, label);
        AddEventListener(MouseEvent.LeftClick, onClick);

        if (title != null) {
            var tooltip = new TextTooltip(title, description, TooltipWidth);
            AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(tooltip));
            AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(tooltip));
            AddEventListener(Event.RemovedFromStage, () => TooltipManager.RemoveTooltip(tooltip));
        }
    }
}
