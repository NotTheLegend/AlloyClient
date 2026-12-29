using System.Collections.Generic;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Display;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Menus;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Game.Components.Hud;

/// <summary> Point at the players from the party panel while they're off the screen. The ones that are almost in the same place share their arrow </summary>
public sealed class PlayerArrows : Sprite {

    private const int GroupDistance = 8;

    private readonly PlayerArrow[] _arrows = new PlayerArrow[PartyData.MaxVisibleMembers];

    public PlayerArrows() {
        MouseEnabled = false;
        for (var i = 0; i < _arrows.Length; i++) {
            _arrows[i] = AddChild(new PlayerArrow());
        }
    }

    public void Update(in Camera camera, int hudWidth) {
        var count = 0;
        if (Settings.PlayerArrows) {
            var area = new Vector2(Stage.StageWidth - hudWidth, Stage.StageHeight);
            foreach (var member in PartyData.PartyMembers) {
                if (member != null && Map.Players.GetValueOrDefault(member.Player.ObjectId) == member.Player) { // the list isn't updated on every frame
                    AddPlayer(member.Player, camera, area, ref count);
                }
            }
        }

        for (var i = 0; i < _arrows.Length; i++) {
            _arrows[i].Show(i < count);
        }
    }

    private void AddPlayer(Player player, in Camera camera, Vector2 area, ref int count) {
        if (!ScreenEdge.TryGetExit(camera, player.Position, Stage.Dimensions, area, out var position, out var angle)) {
            return;
        }

        var distance = GroupDistance * Stage.ScreenScale.X;
        for (var i = 0; i < count; i++) {
            if ((position - new Vector2i(_arrows[i].X, _arrows[i].Y)).ToVector2().LengthSquared < distance * distance) {
                _arrows[i].Players.Add(player);
                return;
            }
        }

        var arrow = _arrows[count++];
        arrow.Players.Clear();
        arrow.Players.Add(player);
        arrow.Place(position, angle);
    }

    private sealed class PlayerArrow : Sprite {

        private const uint OutlineColor = 0xFFFFFF;
        private const uint ArrowColor = 0x3FC752;
        private const int ArrowSize = 8;
        private const int HoverSize = 11;
        private const int ArrowGap = 3; // from the edge of the screen

        public readonly List<Player> Players = [];

        private readonly Polygon _arrow = new();
        private PlayerGroupTooltip _tooltip;
        private float _angle = float.NaN;
        private bool _isMouseOver;

        public PlayerArrow() {
            Visible = false;
            _arrow.Graphics.SetOutline(1, OutlineColor);
            _arrow.Graphics.SetDropShadow(new DropShadow(8));
            AddChild(_arrow);

            AddEventListener(MouseEvent.MouseOver, () => SetMouseOver(true));
            AddEventListener(MouseEvent.MouseOut, () => SetMouseOver(false));
            AddEventListener(MouseEvent.LeftClick, OnClick);
            AddEventListener(Event.RemovedFromStage, RemoveTooltip);
        }

        public void Place(Vector2i position, float angle) {
            (X, Y) = (position.X, position.Y);
            Scale = Stage.ScreenScale;
            if (angle != _angle) {
                _angle = angle;
                DrawArrow();
            }
        }

        /// <summary> Has to be called once it has all of its players </summary>
        public void Show(bool isShown) {
            Visible = isShown;
            if (!isShown) {
                _isMouseOver = false;
            }

            if (!_isMouseOver || MenuManager.IsOpen) {
                RemoveTooltip();
            } else if (_tooltip == null) {
                TooltipManager.AddTooltip(_tooltip = new PlayerGroupTooltip(Players));
            } else if (!_tooltip.HasSamePlayers(Players)) {
                _tooltip.SetPlayers(Players);
            }
        }

        private void SetMouseOver(bool isMouseOver) {
            _isMouseOver = isMouseOver;
            DrawArrow();
        }

        private void OnClick() {
            MenuManager.Open(new PlayerGroupMenu(Players));
            RemoveTooltip();
        }

        private void RemoveTooltip() {
            if (_tooltip != null) {
                TooltipManager.RemoveTooltip(_tooltip);
                _tooltip = null;
            }
        }

        private void DrawArrow() {
            var size = _isMouseOver ? HoverSize : ArrowSize;
            var (sin, cos) = MathF.SinCos(_angle * MathHelper.DegToRad);
            var end = ArrowGap + size;

            var g = _arrow.Graphics;
            g.Clear();
            g.BeginFill(ArrowColor);
            g.MoveTo(ArrowGap * cos, ArrowGap * sin);
            g.LineTo(end * cos - size * sin, end * sin + size * cos);
            g.LineTo(end * cos + size * sin, end * sin - size * cos);
            g.EndFill();
        }
    }
}
