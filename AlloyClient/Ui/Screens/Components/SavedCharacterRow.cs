using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Ui.Screens.Components;

public sealed class SavedCharacterRow : CharacterRow {

    public static readonly EventType<Event> DeleteEvent = "deleteCharacter";

    private const int IconSize = 74;
    private const int DeleteX = RowWidth - 54;
    private const int MaxedStatsX = DeleteX - 23;

    public readonly SavedCharacter Character;

    private CharacterTooltip _tooltip;

    public SavedCharacterRow(SavedCharacter character) : base(0x5C5C5C, 0x7F7F7F, $"{ObjectLibrary.TypeToObjectProps[character.ObjectType].DisplayName} {character.Level}") {
        Character = character;
        AddChild(new CharacterIcon(character, 2, 2, IconSize));

        var nextFame = FameUtils.NextStarFame(ClassUtils.GetBestFame(character.ObjectType), character.CurrentFame);
        if (nextFame > 0) {
            AddQuest($"Class Quest: {character.CurrentFame} of {nextFame} Fame");
        }

        var maxedStats = ClassUtils.GetMaxedStats(character);
        AddChild(new SimpleText(new TextConfig {
            Text = $"{maxedStats}/{ClassUtils.StatCount}", X = MaxedStatsX, Y = RowHeight / 2, FontSize = 24, FontType = FontType.Bold, Color = Color.RGB(maxedStats == ClassUtils.StatCount ? 0xFCDF00u : 0xB3B3B3u), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.MiddleRight
        }));

        var deleteButton = AddChild(new DeleteButton());
        deleteButton.X = DeleteX;
        deleteButton.Y = (RowHeight - DeleteButton.Size) / 2;
        deleteButton.AddEventListener(MouseEvent.LeftClick, args => {
            args.StopImmediatePropagation(); // the row starts the game
            DispatchEvent(new Event(DeleteEvent));
        });

        AddEventListener(Event.RemovedFromStage, RemoveTooltip);
    }

    protected override void SetOver(bool over) {
        base.SetOver(over);
        if (!over) {
            RemoveTooltip();
        } else if (_tooltip == null) {
            _tooltip = new CharacterTooltip(Character);
            TooltipManager.AddTooltip(_tooltip);
        }
    }

    private void RemoveTooltip() {
        if (_tooltip != null) {
            TooltipManager.RemoveTooltip(_tooltip);
            _tooltip = null;
        }
    }

    private class DeleteButton : Sprite {

        public const int Size = 30;
        private const int Margin = 7;
        private const float Thickness = 3.3f;

        private static readonly ColorTransform OverColor = new(1f, 0.33f, 0.33f, 1f);

        public DeleteButton() {
            MouseChildren = false;
            TabEnabled = true;
            AddChild(new CutEdgePanel(0x4A4A4A, 0x676767, 1, 5)).Resize(Size, Size);

            var cross = AddChild(new Sprite());
            DrawCross(cross.Graphics);
            AddEventListener(MouseEvent.MouseOver, () => cross.ColorTransformation = OverColor);
            AddEventListener(MouseEvent.MouseOut, () => cross.ColorTransformation = ColorTransform.Default);
        }

        private static void DrawCross(VectorGraphics g) {
            const float start = Margin;
            const float end = Size - Margin;

            g.BeginFill(0xFFFFFF);
            g.MoveTo(start + Thickness, start);
            g.LineTo(end, end - Thickness);
            g.LineTo(end - Thickness, end);
            g.LineTo(start, start + Thickness);
            g.LineTo(start + Thickness, start);
            g.EndFill();
            g.BeginFill(0xFFFFFF);
            g.MoveTo(end - Thickness, start);
            g.LineTo(end, start + Thickness);
            g.LineTo(start + Thickness, end);
            g.LineTo(start, end - Thickness);
            g.LineTo(end - Thickness, start);
            g.EndFill();
        }
    }
}