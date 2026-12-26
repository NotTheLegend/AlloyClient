using AlloyClient.Ui.Components.Tooltips;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components;

namespace AlloyClient.Display;

public sealed class TooltipManager : UiContainer {

    private static TooltipManager _instance;
    
    private static Tooltip _current;

    public TooltipManager() {
        _instance = this;
        MouseEnabled = false;
    }

    public static void AddTooltip(Tooltip tooltip) {
        if (_current != null)
            _instance.RemoveChild(_current);

        _current = tooltip;
        _instance.AddChild(_current);
    }
    
    public static void AddTooltip(Tooltip tooltip, DisplayObject target) {
        tooltip.Target = target;
        AddTooltip(tooltip);
    }

    public static void RemoveTooltip(Tooltip tooltip) {
        if (_current != tooltip) return;
        _instance.RemoveChild(_current);
    }
}