using AlloyClient.Assets.Libraries;
using AlloyClient.Display;
using AlloyClient.Game.Objects;
using AlloyClient.Game.Objects.Enums;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using AlloyClient.Ui;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Utils;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Panels;

public sealed class SellableObjectPanel : Panel {

    private const int PanelHeight = 100;

    private const int NameX = 53;

    private const int BuyButtonY = 64;
    private const int RequirementY = 68;

    private readonly SellableObject _owner;

    private readonly ObjectRect _icon;
    private readonly SimpleText _dosesText;
    private readonly SimpleText _nameText;
    private readonly BuyButton _buyButton;
    private readonly RichText _requirementText;

    private ushort _soldType;

    private object _hovered;
    private Tooltip _tooltip;

    public SellableObjectPanel(SellableObject owner) {
        _owner = owner;

        AddChild(new ColorRect(new ColorRectConfig { Width = InteractPanel.PanelWidth, Height = PanelHeight, Alpha = 0f })); // hit area for the tooltip

        _icon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas(owner.SoldType), X = 9, Y = 4, Width = 40, Height = 40 }));
        _dosesText = AddChild(new SimpleText(new TextConfig { X = 9, Y = 2, FontSize = 14 }));
        _nameText = AddChild(new SimpleText(new TextConfig {
            X = NameX, FontSize = 19, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = InteractPanel.PanelWidth - NameX, Layout = new TextLayout(TextAlign.Center)
        }));

        _buyButton = AddChild(new BuyButton("", 19, owner.Price, owner.Currency, 7));
        _buyButton.Y = BuyButtonY;
        _buyButton.AddEventListener(MouseEvent.LeftClick, OnInteractKey);

        _requirementText = AddChild(new RichText(new TextConfig {
            Y = RequirementY, FontSize = 19, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = InteractPanel.PanelWidth, Layout = new TextLayout(TextAlign.Center)
        }));

        AddEventListener(MouseEvent.MouseOver, OnMouseOver);
        AddEventListener(MouseEvent.MouseOut, OnMouseOut);
        AddEventListener(Event.RemovedFromStage, HideTooltip);

        Update();
    }

    public override void Update() {
        if (_soldType != _owner.SoldType) {
            UpdateItem();
        }

        _requirementText.SetText(GetRequirement());

        _buyButton.Visible = _requirementText.Text == "";
        _buyButton.SetPrice(_owner.Price, _owner.Currency);
        _buyButton.SetState(!Client.IsBuying);
        _buyButton.X = (InteractPanel.PanelWidth - _buyButton.Width) / 2;
    }

    protected override void OnInteractKey() {
        if (Client.IsBuying || GetRequirement() != "") {
            return;
        }

        Client.IsBuying = true;

        var packet = Buy.CreatePacket();
        packet.ObjectId = _owner.ObjectId;
        Client.QueuePacket(packet);
    }

    private void UpdateItem() {
        _soldType = _owner.SoldType;

        _icon.SetTexture(TextureHelper.FromGameAtlas(_soldType));
        _dosesText.SetText(ObjectLibrary.TypeToItem.TryGetValue(_soldType, out var item) && item.Doses > 0 ? $"{item.Doses}" : "");
        _nameText.SetText(_owner.SoldName);
        _nameText.Y = _nameText.Height switch {
            > 50 => 0, // three lines
            > 30 => 5,
            _ => 20
        };

        if (_tooltip != null) {
            ShowTooltip();
        }
    }

    private string GetRequirement() {
        var player = Map.LocalPlayer;
        if (player.Stars < _owner.RankRequired) {
            return $"Rank Required: %[style=normal, color=0xB3B3B3]{_owner.RankRequired} %[symbol={FameUtils.StarsToSymbol(_owner.RankRequired)}]";
        }

        return player.GuildRank < _owner.GuildRankRequired ? $"%[color=0xFF0000]{(GuildRank)_owner.GuildRankRequired} Rank Required" : "";
    }

    private void OnMouseOver(MouseEvent args) {
        _hovered = args.Target;
        if (_tooltip == null) {
            ShowTooltip();
        }
    }

    // going to the button sends its MouseOver first
    private void OnMouseOut(MouseEvent args) {
        if (args.Target == _hovered) {
            HideTooltip();
        }
    }

    private void ShowTooltip() {
        _tooltip = ObjectLibrary.TypeToItem.TryGetValue(_soldType, out var item) ? new EquipmentToolTip(item) : new TextTooltip(_owner.SoldName, _owner.SoldDescription ?? "", 240);
        TooltipManager.AddTooltip(_tooltip);
    }

    private void HideTooltip() {
        TooltipManager.RemoveTooltip(_tooltip);
        _tooltip = null;
    }
}
