using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Buttons;

namespace AlloyClient.Game.Components.Hud.Panels;

public class PortalPanel : Panel {

    private const int ButtonY = 76; // leaves room for a name on two lines

    private readonly Entity _portal;

    private readonly bool _locked;
    
    private readonly SimpleText _fullText;

    private readonly TextButton _enterButton;

    public PortalPanel(Entity entity) {
        _portal = entity;
        _locked = entity.Properties.LockedPortal;

        var txt = _portal.Properties.DisplayName;

        if (_locked && txt.StartsWith("Locked", StringComparison.Ordinal)) {
            txt = txt[7..];
        }

        var name = new SimpleText(new TextConfig {
            Y = 16,
            MaxWidth = InteractPanel.PanelWidth,
            Layout = new TextLayout(TextAlign.Center),
            Text = txt,
            FontSize = 22,
            FontType = FontType.Bold
        });
        AddChild(name);
        
        _fullText = new SimpleText(new TextConfig {
            X = InteractPanel.PanelWidth / 2,
            Y = ButtonY,
            Text = _locked ? "Locked" : "Full",
            FontSize = 20,
            FontType = FontType.Bold,
            Color = Color.RGB(0xFF0000),
            Anchor = UiAnchor.TopMiddle
        });

        _enterButton = new TextButton(new TextButtonConfig {
            Text = "Enter",
            FontSize = 20,
            OnClicked = OnInteractKey,
            FontType = FontType.Bold,
            X = InteractPanel.PanelWidth / 2,
            Y = ButtonY,
            Anchor = UiAnchor.TopMiddle
        });
        AddChild(_enterButton);
        
        AddEventListener(Event.AddedToStage, () => { AddEventListener(Event.EnterFrame, OnFrameEnter);});
        AddEventListener(Event.RemovedFromStage, () => { RemoveEventListener(Event.EnterFrame, OnFrameEnter);});
    }

    protected override void OnInteractKey() {
        var pkt = UsePortal.CreatePacket();
        pkt.ObjectId = _portal.ObjectId;
        Client.QueuePacket(pkt);
    }

    private void OnFrameEnter() {
        if ((!_portal.PortalUsable || _locked) && Contains(_enterButton)) {
            RemoveChild(_enterButton);
            AddChild(_fullText);
        }

        if ((_portal.PortalUsable && !_locked) && Contains(_fullText)) {
            RemoveChild(_fullText);
            AddChild(_enterButton);
        }
    }
}