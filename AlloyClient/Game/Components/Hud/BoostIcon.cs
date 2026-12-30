using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud;

/// <summary> Only shown while there's a loot boost, the time left is in its tooltip. Same as the Flash client </summary>
public sealed class BoostIcon : ObjectRect {

    private const int IconIndex = 22;

    private int _dropTime;
    private int _tierTime;
    private BoostTooltip _tooltip;

    public BoostIcon(int size) : base(new ObjectRectConfig {
        Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", IconIndex, 1), Width = size, Height = size, MouseEnabled = true
    }) {
        Visible = false;
        AddEventListener(MouseEvent.MouseOver, ShowTooltip);
        AddEventListener(MouseEvent.MouseOut, HideTooltip);
        AddEventListener(Event.RemovedFromStage, HideTooltip);
    }

    /// <summary> Both in seconds, 0 without the boost </summary>
    public void Update(int dropTime, int tierTime) {
        if (dropTime == _dropTime && tierTime == _tierTime) {
            return;
        }

        _dropTime = dropTime;
        _tierTime = tierTime;
        Visible = dropTime > 0 || tierTime > 0;
        if (Visible) {
            _tooltip?.Update(dropTime, tierTime);
        } else {
            HideTooltip();
        }
    }

    private void ShowTooltip() {
        HideTooltip();
        _tooltip = new BoostTooltip("Active Boosts", "1.5x drop rate", "Tier level increased");
        _tooltip.Update(_dropTime, _tierTime);
        TooltipManager.AddTooltip(_tooltip);
    }

    private void HideTooltip() {
        if (_tooltip == null) {
            return;
        }

        TooltipManager.RemoveTooltip(_tooltip);
        _tooltip = null;
    }
}
