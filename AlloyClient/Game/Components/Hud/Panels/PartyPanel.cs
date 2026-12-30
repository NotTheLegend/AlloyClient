using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Menus;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Game.Components.Hud.Panels;

/// <summary> The closest players, the locked ones go first </summary>
public sealed class PartyPanel : Panel {

    private const int Columns = 2;
    private const int StartY = 4;

    private readonly PartyMemberItem[] _items = new PartyMemberItem[PartyData.MaxVisibleMembers];

    private PartyMemberItem _hovered;
    private PlayerTooltip _tooltip;

    public PartyPanel() {
        for (var i = 0; i < _items.Length; i++) {
            var item = AddChild(new PartyMemberItem());
            item.X = i % Columns * PartyMemberItem.ItemWidth;
            item.Y = StartY + i / Columns * PartyMemberItem.ItemHeight;
            item.AddEventListener(MouseEvent.MouseOver, () => OnItemOver(item));
            item.AddEventListener(MouseEvent.MouseOut, () => OnItemOut(item));
            item.AddEventListener(MouseEvent.LeftClick, () => OnItemClick(item));
            _items[i] = item;
        }

        AddEventListener(Event.RemovedFromStage, StopHover);
    }

    public override void Update() {
        // the players stay in their place while one is being chosen
        var isFrozen = _hovered != null || MenuManager.IsOpen;
        for (var i = 0; i < _items.Length; i++) {
            var player = isFrozen ? _items[i].Player : PartyData.PartyMembers[i]?.Player;
            _items[i].Update(IsInMap(player) ? player : null);
        }

        if (_hovered is { Player: null }) { // left while the mouse was over them
            StopHover();
        }

        _tooltip?.Update();
    }

    private static bool IsInMap(Player player) => player != null && Map.Players.TryGetValue(player.ObjectId, out var current) && current == player;

    private void OnItemOver(PartyMemberItem item) {
        StopHover();
        if (item.Player == null) {
            return;
        }

        _hovered = item;
        if (!MenuManager.IsOpen) {
            _tooltip = new PlayerTooltip(item.Player);
            TooltipManager.AddTooltip(_tooltip);
        }
    }

    private void OnItemOut(PartyMemberItem item) {
        if (item == _hovered) {
            StopHover();
        }
    }

    private void OnItemClick(PartyMemberItem item) {
        if (item.Player == null) {
            return;
        }

        RemoveTooltip();
        MenuManager.Open(new PlayerMenu(item.Player));
    }

    private void StopHover() {
        _hovered = null;
        RemoveTooltip();
    }

    private void RemoveTooltip() {
        if (_tooltip == null) {
            return;
        }

        TooltipManager.RemoveTooltip(_tooltip);
        _tooltip = null;
    }
}
