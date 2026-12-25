using AlloyClient.Game.Objects;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Ui.Components.Buttons;

namespace AlloyClient.Game.Components.Hud.Panels;

public class PortalPanel : Panel {

    private const string LockedPrefix = "Locked ";

    private const int NameY = 17;
    private const int TwoLineNameY = 10;
    private const int StatusY = 67;
    private const int ButtonY = 68;
    private const int ButtonWidth = 65;
    private const int ButtonHeight = 32;

    private readonly Entity _portal;

    private readonly bool _locked;

    private readonly SimpleText _nameText;

    private readonly SimpleText _statusText;

    private readonly CutEdgeButton _enterButton;

    protected virtual bool CanEnter => !_locked && (!_portal.Properties.RealmPortal || _portal.PortalUsable);

    public PortalPanel(Entity entity) : this(entity, entity.Properties.LockedPortal ? "Locked" : "Full") { }

    protected PortalPanel(Entity entity, string status) {
        _portal = entity;
        _locked = entity.Properties.LockedPortal;

        _nameText = AddChild(CreateText("", NameY, Color.White));
        _statusText = CreateText(status, StatusY, Color.RGB(0xFF0000));

        _enterButton = AddChild(new CutEdgeButton("Enter", ButtonWidth, ButtonHeight, 19));
        _enterButton.X = (InteractPanel.PanelWidth - ButtonWidth) / 2;
        _enterButton.Y = ButtonY;
        _enterButton.AddEventListener(MouseEvent.LeftClick, OnInteractKey);

        Update();
    }

    public override void Update() {
        var name = GetName();
        if (name != _nameText.Text) {
            _nameText.SetText(name);
            _nameText.Y = _nameText.Height > 36 ? TwoLineNameY : NameY;
        }

        if (!CanEnter && Contains(_enterButton)) {
            RemoveChild(_enterButton);
            AddChild(_statusText);
        }

        if (CanEnter && Contains(_statusText)) {
            RemoveChild(_statusText);
            AddChild(_enterButton);
        }
    }

    protected override void OnInteractKey() {
        var pkt = UsePortal.CreatePacket();
        pkt.ObjectId = _portal.ObjectId;
        Client.QueuePacket(pkt);
    }

    protected virtual string GetName() {
        var name = string.IsNullOrEmpty(_portal.Name) ? _portal.Properties.DisplayName : _portal.Name;
        return _locked && name.StartsWith(LockedPrefix, StringComparison.Ordinal) ? name[LockedPrefix.Length..] : name;
    }

    private static SimpleText CreateText(string text, int y, Color color) => new(new TextConfig {
        Text = text, Y = y, FontSize = 22, FontType = FontType.Bold, Color = color, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = InteractPanel.PanelWidth, Layout = new TextLayout(TextAlign.Center)
    });
}