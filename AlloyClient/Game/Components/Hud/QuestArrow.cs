using Alloy.Engine;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Assets.Libraries;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud;

/// <summary> Points at the player's quest from the edge of the screen while it's too far away to see, same as the Flash client </summary>
public sealed class QuestArrow : Sprite {

    public const uint OutlineColor = 0xF98441;
    private const uint ArrowColor = 0xC52222;
    private const uint BoxColor = 0x5C1D1D;
    private const uint TitleColor = 0xFC8642;
    private const uint NameColor = 0xB3B3B3;

    private const int ArrowSize = 11;
    private const int ArrowGap = 3; // from the edge of the screen
    private const int BoxDistance = 26; // from the edge of the screen to what's inside of the box
    private const int BoxPadding = 6;
    private const int PortraitSize = 40;
    private const int TitleHeight = 32;
    private const int EdgeMargin = 5;

    private readonly Polygon _arrow = new();
    private readonly Sprite _box = new();
    private readonly CutEdgePanel _background = new(BoxColor, TitleColor, 1, 4);

    private Entity _quest;
    private bool _isFull; // has the name too, otherwise it's only the portrait
    private Vector2i _boxSize;
    private float _angle = float.NaN; // from the edge of the screen to the arrow, in degrees

    public QuestArrow() {
        // Clicks go through it to keep shooting
        MouseEnabled = false;
        MouseChildren = false;
        Visible = false;

        _arrow.Graphics.SetOutline(1, OutlineColor);
        _arrow.Graphics.SetDropShadow(new DropShadow(8));
        AddChild(_box);
        AddChild(_arrow);
    }

    public void Update(in Camera camera, int hudWidth) {
        var quest = Map.GetQuest();
        var area = new Vector2(Stage.StageWidth - hudWidth, Stage.StageHeight);
        if (quest == null || !TryPlace(camera, quest, area, out var angle)) {
            Visible = false;
            return;
        }

        Scale = Stage.ScreenScale;
        if (angle != _angle) {
            DrawArrow(angle);
        }

        var isFull = Visible && IsMouseOver();
        if (quest != _quest || isFull != _isFull) {
            FillBox(quest, isFull);
        }

        PlaceBox(angle);
        Visible = true;
    }

    /// <summary> Moves it to where the line from the player to the quest leaves the screen </summary>
    /// <returns> False if the quest is on the screen </returns>
    private bool TryPlace(in Camera camera, Entity quest, Vector2 area, out float angle) {
        angle = 0;
        var start = camera.WorldToScreen(Map.LocalPlayer.Position, Stage.Dimensions).ToVector2();
        var line = camera.WorldToScreen(quest.Position, Stage.Dimensions).ToVector2() - start;
        var progress = Math.Min(GetExit(start.X, line.X, area.X), GetExit(start.Y, line.Y, area.Y));
        if (progress >= 1) {
            return false;
        }

        var position = start + line * progress;
        X = (int)position.X;
        Y = (int)position.Y;
        angle = MathF.Atan2(-line.Y, -line.X) * MathHelper.RadToDeg;

        // So the box always fits
        if (position.X < EdgeMargin) {
            angle = Math.Clamp(angle, -45, 45);
        } else if (position.X > area.X - EdgeMargin) {
            angle = angle > 0 ? Math.Max(angle, 135) : Math.Min(angle, -135);
        }

        if (position.Y < EdgeMargin) {
            angle = Math.Clamp(angle, 45, 135);
        } else if (position.Y > area.Y - EdgeMargin) {
            angle = Math.Clamp(angle, -135, -45);
        }

        return true;
    }

    // How much of the line is inside, more than 1 if it never leaves
    private static float GetExit(float start, float length, float size) => length switch {
        > 0 => (size - start) / length,
        < 0 => -start / length,
        _ => float.MaxValue
    };

    private bool IsMouseOver() {
        var mouse = GetRelativeMousePosition();
        if (mouse.ToVector2().Length <= ArrowGap + ArrowSize) {
            return true;
        }

        var position = mouse - new Vector2i(_box.X, _box.Y);
        return position.X >= 0 && position.Y >= 0 && position.X < _boxSize.X && position.Y < _boxSize.Y;
    }

    private void DrawArrow(float angle) {
        _angle = angle;
        var (sin, cos) = MathF.SinCos(angle * MathHelper.DegToRad);
        const int end = ArrowGap + ArrowSize;

        var g = _arrow.Graphics;
        g.Clear();
        g.BeginFill(ArrowColor);
        g.MoveTo(ArrowGap * cos, ArrowGap * sin);
        g.LineTo(end * cos - ArrowSize * sin, end * sin + ArrowSize * cos);
        g.LineTo(end * cos + ArrowSize * sin, end * sin - ArrowSize * cos);
        g.EndFill();
    }

    private void FillBox(Entity quest, bool isFull) {
        _quest = quest;
        _isFull = isFull;
        _box.RemoveChildren();
        _box.AddChild(_background);

        var textureData = ObjectLibrary.TypeToTextureData[quest.Type];
        var texture = textureData.HasAnimationData ? textureData.AnimatedTextures.FaceRight[0] : textureData.GetTexture();
        var portrait = _box.AddChild(new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.Create(texture, TextureType.GameAtlas), X = BoxPadding, Y = BoxPadding, Width = PortraitSize, Height = PortraitSize
        }));

        var width = PortraitSize;
        var height = PortraitSize;
        if (isFull) {
            var title = _box.AddChild(new SimpleText(new TextConfig {
                Text = "Quest!", X = BoxPadding, Y = BoxPadding, FontSize = 22, FontType = FontType.Bold, Color = Color.RGB(TitleColor)
            }));
            var name = _box.AddChild(new SimpleText(new TextConfig {
                Text = quest.Properties.DisplayName, X = BoxPadding + PortraitSize + BoxPadding, FontSize = 16, FontType = FontType.Bold, Color = Color.RGB(NameColor)
            }));
            portrait.Y += TitleHeight;
            name.Y = portrait.Y + (PortraitSize - name.Height) / 2;
            width = Math.Max(title.Width, PortraitSize + BoxPadding + name.Width);
            height += TitleHeight;
        }

        _boxSize = new Vector2i(width + BoxPadding * 2, height + BoxPadding * 2);
        _background.Resize(_boxSize.X, _boxSize.Y);
    }

    private void PlaceBox(float angle) {
        var width = _boxSize.X - BoxPadding * 2;
        var height = _boxSize.Y - BoxPadding * 2;
        var (sin, cos) = MathF.SinCos(angle * MathHelper.DegToRad);
        var x = BoxDistance * cos;
        var y = BoxDistance * sin;

        // On the side of the arrow that goes away from the edge, and slides along with the angle
        if (Math.Abs(angle) is >= 45 and <= 135) {
            x += (width * cos / Math.Abs(sin) - width) / 2;
            y -= angle < 0 ? height : 0;
        } else {
            y += (height * sin / Math.Abs(cos) - height) / 2;
            x -= cos < 0 ? width : 0;
        }

        _box.X = (int)x - BoxPadding;
        _box.Y = (int)y - BoxPadding;
    }
}
