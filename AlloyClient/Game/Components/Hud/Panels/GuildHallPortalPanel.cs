using AlloyClient.Game.Objects;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class GuildHallPortalPanel(Entity entity) : PortalPanel(entity, "Not In Guild") {

    protected override bool CanEnter => !string.IsNullOrEmpty(Map.LocalPlayer.Guild);

    protected override void OnInteractKey() {
        if (CanEnter) {
            base.OnInteractKey();
        }
    }

    protected override string GetName() => "Guild Hall";
}
