using AlloyClient.Display;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Panels;

public class Overlay : UiContainer {

    public virtual bool InputBlocker => true;

    protected Overlay() {
        IsModal = true;
    }

    public virtual void CloseOverlay() => OverlayManager.Clear();
}