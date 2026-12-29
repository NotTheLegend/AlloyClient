using AlloyClient.Game.Components.Hud.Panels;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Util;
using Alloy.UiLib.Core;
using Alloy.UiLib.Signals;

namespace AlloyClient.Game.Components.Hud;

public sealed class InteractPanel : Sprite {

    public const int Margin = 8;
    public const int PanelWidth = HudView.HudWidth - Margin * 2;

    public static readonly SingleSignal<RequestPanel> AddOverride = new();

    private Entity _currentObject;

    private Panel _currentPanel;

    private RequestPanel _overridePanel;

    private readonly PartyPanel _partyPanel = new();

    public InteractPanel() {
        AddOverride.Set(SetOverride);
    }

    private void SetOverride(RequestPanel panel) {
        RemoveChild(_overridePanel);
        SetPanel(null);
        _currentObject = null;
        _overridePanel = panel;
        AddChild(_overridePanel);
    }
    

    public void Update() {
        if (_overridePanel != null) {
            _overridePanel.Update();
            if (!_overridePanel.IsOver) {
                return;
            }

            RemoveChild(_overridePanel);
            _overridePanel = null;
        }

        if (!EntityUtils.FindClosestInteractableInRadius(Map.LocalPlayer.Position, 1f, out var obj)) {
            _currentObject = null;
            SetPanel(_partyPanel);
            _partyPanel.Update();
            return;
        }

        if (obj == _currentObject && _currentPanel != null) {
            _currentPanel.Update();
            return;
        }
        
        _currentObject = obj;
        SetPanel(GetInteractPanel(_currentObject));
    }

    private void SetPanel(Panel panel) {
        if (panel == _currentPanel) {
            return;
        }
        
        RemoveChild(_currentPanel);
        _currentPanel = panel;

        if (_currentPanel == null)
            return;
        
        AddChild(_currentPanel);
    }
    
    public static bool IsInteractiveObject(Entity entity) {
        return entity.Properties.Class switch {
            "Container" => true,
            "OneWayContainer" => true,
            "Portal" => true,
            "GuildHallPortal" => true,
            "ReskinVendor" => true,
            "Merchant" => true,
            "GuildMerchant" => true,
            "ClosedVaultChest" => true,
            "ClosedGiftChest" => true,
            "CharacterChanger" => true,
            "GuildRegister" => true,
            "GuildBoard" => true,
            "GuildChronicle" => true,
            "NameChanger" => true,
            _ => false
        };
    }

    private static Panel GetInteractPanel(Entity entity) {
        if (entity == null)
            return null;
        
        return entity.Properties.Class switch {
            "Container" => new ContainerPanel(entity, false),
            "OneWayContainer" => new ContainerPanel(entity, true),
            "Portal" => new PortalPanel(entity),
            "GuildHallPortal" => new GuildHallPortalPanel(entity),
            "ReskinVendor" => new WardrobePanel(),
            "CharacterChanger" => new CharacterChangerPanel(),
            "GuildRegister" => new GuildRegisterPanel(),
            "GuildBoard" => new GuildBoardPanel(),
            "GuildChronicle" => new GuildChroniclePanel(),
            "NameChanger" => new NameChangerPanel(),
            "ClosedGiftChest" => new TextPanel("Gift chest is empty"),
            "Merchant" or "GuildMerchant" or "ClosedVaultChest" => new SellableObjectPanel((SellableObject)entity),
            _ => null
        };
    }
}