using System.Collections.Generic;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Ui.Components.Menus;

public sealed class PlayerGroupMenu : Menu {

    private const int MinWidth = 154;

    private readonly List<Player> _players;

    private readonly Sprite _teleport;
    private readonly ObjectRect _teleportIcon;
    private readonly SimpleText _teleportText;

    private bool _teleportHover;

    public PlayerGroupMenu(List<Player> players) {
        _players = [..players];

        var y = 0;
        var width = MinWidth;
        if (Map.AllowPlayerTeleport) {
            _teleport = Content.AddChild(new Sprite());
            _teleport.AddChild(new ColorRect(new ColorRectConfig { Width = MinWidth, Height = 28, Alpha = 0f })); // hit area
            _teleportIcon = _teleport.AddChild(new ObjectRect(new ObjectRectConfig {
                Texture = TextureHelper.FromGameAtlas("lofiInterface2", 3),
                Width = 28,
                Height = 28
            }));
            _teleportText = _teleport.AddChild(new SimpleText(new TextConfig {
                Text = "Teleport",
                FontSize = 18,
                FontType = FontType.Bold,
                GlowStyle = new GlowStyle(Color.Black, 0.5f),
                X = 34,
                Y = 4
            }));
            _teleport.AddEventListener(MouseEvent.MouseOver, OnTeleportOver);
            _teleport.AddEventListener(MouseEvent.MouseOut, OnTeleportOut);
            _teleport.AddEventListener(MouseEvent.LeftClick, OnTeleportClick);

            Content.AddChild(new ColorRect(new ColorRectConfig { Y = 34, Width = MinWidth, Height = 1, Color = Color.RGB(0x1C1C1C), MouseEnabled = false }));
            y = 42;
        }

        foreach (var player in _players) {
            var row = Content.AddChild(new PlayerListItem(player));
            row.Y = y;
            y += PlayerListItem.RowHeight;
            width = Math.Max(width, row.Width);
        }

        Layout(width, y);
    }

    protected override void OnAddedToStage() {
        base.OnAddedToStage();
        AddEventListener(Event.EnterFrame, UpdateTeleport);
    }

    protected override void OnRemovedFromStage() {
        base.OnRemovedFromStage();
        RemoveEventListener(Event.EnterFrame, UpdateTeleport);
    }

    // grey while on cooldown, brighter on hover
    private void UpdateTeleport() {
        if (_teleport == null || Map.LocalPlayer == null) {
            return;
        }

        var transform = Map.LocalPlayer.MsUntilTeleport > 0 ? Transforms.Dark : _teleportHover ? Transforms.Bright : Transforms.Default;
        _teleportIcon.ColorTransformation = transform;
        _teleportText.ColorTransformation = transform;
    }

    private void OnTeleportOver() => _teleportHover = true;

    private void OnTeleportOut() => _teleportHover = false;

    private void OnTeleportClick() {
        var self = Map.LocalPlayer;
        if (self == null) {
            return;
        }

        var target = _players.Find(self.CanTeleportTo);
        if (target != null) {
            self.TeleportTo(target);
        } else {
            Player.AddErrorLine("No players are eligible for teleporting");
        }

        MenuManager.Close();
    }
}
