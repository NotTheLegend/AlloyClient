using System.Collections.Generic;
using AlloyClient.Game.Objects;
using Alloy.UiLib.Core;
using Alloy.UiLib.Rendering;

namespace AlloyClient.Game.Components.Hud;

public sealed class MinimapLayer : Sprite {

    private const int MaxEntities = 1000;
    private const int VertexSize = MaxEntities * 6;
    private const float DotSize = 3.25f;

    private int _count;

    private readonly List<(Player Player, Vector2 Position)> _playerDots = [];

    private static Entity _focus;

    public MinimapLayer() {
        TextureId = TextureType.SolidColor;
        MouseEnabled = false;
        GetGraphicsBuffer(VertexSize);
    }

    public static void SetFocus(Entity entity) => _focus = entity;

    public void Clear() {
        EnsureBufferLength(_count = 0);
        _playerDots.Clear();
    }

    // players whose dot is within distance of a point, in minimap pixels
    public void GetPlayersNear(Vector2 point, float distance, List<Player> result) {
        foreach (var (player, position) in _playerDots) {
            if (Vector2.DistanceSquared(point, position) < distance * distance) {
                result.Add(player);
            }
        }
    }
    
    public void Draw(Vector2 center, float size) {
        var data = GetGraphicsBuffer(VertexSize);
        _count = 0;
        _playerDots.Clear();

        // players and the quest go last so they're drawn on top and always have room
        var quest = Map.GetQuest();
        var maxOthers = MaxEntities - Map.Players.Count - 1;
        foreach (var entity in Map.Entities.Values) {
            if (_count >= maxOthers) {
                break;
            }

            if (entity is not Player && entity != quest && GetColor(entity, out var color)) {
                AddDot(data, (entity.Position - center) / size, color);
            }
        }

        if (quest != null) {
            AddDot(data, (quest.Position - center) / size, Color.RGB(QuestArrow.OutlineColor));
        }

        foreach (var player in Map.Players.Values) {
            if (_count >= MaxEntities) {
                break;
            }

            if (player == _focus) {
                continue;
            }

            // todo: paused 0x7F7F7F
            var position = AddDot(data, (player.Position - center) / size, Color.RGB(player.IsPartyMember ? Player.PartyNameColor : player.IsFellowGuild ? 0x00FF00u : 0xFFFF00u));
            _playerDots.Add((player, position));
        }

        EnsureBufferLength(_count * 6);
    }

    private static bool GetColor(Entity entity, out Color color) {
        var props = entity.Properties;
        if (props.NoMiniMap) {
            color = default;
            return false;
        }

        if (props.Class is "Portal" or "GuildHallPortal") {
            color = Color.RGB(0x0000FF);
        } else if (props.Static) {
            color = default;
        } else if (props.IsEnemy) {
            color = Color.RGB(0xFF0000);
        } else if (props.Class == "Character") {
            color = entity.GetDominateColor();
        } else {
            color = default;
        }

        return color.A != 0;
    }

    // ratio is -1 to 1 inside the minimap, anything further gets pinned to the edge
    private Vector2 AddDot(Span<VertexUi> data, Vector2 ratio, Color color) {
        var edge = Math.Max(Math.Abs(ratio.X), Math.Abs(ratio.Y));
        if (edge > 1) {
            ratio /= edge;
        }

        const float half = Minimap.MapSize / 2f;
        var pos = Vector2.Clamp(new Vector2(half) + ratio * half, new Vector2(DotSize), new Vector2(Minimap.MapSize - DotSize));
        var i = _count * 6;

        data[i + 0] = new VertexUi(new Vector2(pos.X - DotSize, pos.Y - DotSize), color);
        data[i + 1] = new VertexUi(new Vector2(pos.X + DotSize, pos.Y - DotSize), color);
        data[i + 2] = new VertexUi(new Vector2(pos.X + DotSize, pos.Y + DotSize), color);
        data[i + 3] = new VertexUi(new Vector2(pos.X - DotSize, pos.Y - DotSize), color);
        data[i + 4] = new VertexUi(new Vector2(pos.X + DotSize, pos.Y + DotSize), color);
        data[i + 5] = new VertexUi(new Vector2(pos.X - DotSize, pos.Y + DotSize), color);

        _count++;
        return pos;
    }
}
