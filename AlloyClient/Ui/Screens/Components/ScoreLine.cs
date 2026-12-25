using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class ScoreLine : Sprite {

    public const uint FameColor = 0xFFC800;

    private const int NameRight = 547;
    private const int ValueX = 600;
    private const int TooltipWidth = 240;
    private const double CountTime = 500;

    private readonly string _prefix;
    private readonly int _value;
    private readonly string _unit;
    private readonly SimpleText _valueText;
    private readonly ObjectRect _fameIcon;

    private TextTooltip _tooltip;
    private double _countStart;

    public ScoreLine(string name, string prefix, int value, string unit, uint valueColor, int fontSize = 24, uint nameColor = 0xB3B3B3) {
        _prefix = prefix;
        _value = value;
        _unit = unit;
        MouseChildren = false;

        var nameText = AddText(name, NameRight, fontSize, nameColor);
        nameText.X -= (int)nameText.TextWidth; // an anchor would move it up or down
        _valueText = AddText("", ValueX, fontSize, valueColor);
        _fameIcon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE0), Y = 2, Width = fontSize, Height = fontSize }));
        _fameIcon.Visible = valueColor == FameColor;
        ShowValue(value);
    }

    // From 0, starts when the line gets on the screen
    public void CountUp() {
        ShowValue(0);
        AddEventListener(Event.AddedToStage, () => {
            _countStart = Stage.GameTime.TotalMs;
            AddEventListener(Event.EnterFrame, UpdateCount);
        });
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, UpdateCount));
    }

    private void UpdateCount() {
        var progress = Math.Min(1, (Stage.GameTime.TotalMs - _countStart) / CountTime);
        ShowValue((int)(_value * progress));
        if (progress == 1) {
            RemoveEventListener(Event.EnterFrame, UpdateCount);
        }
    }

    private void ShowValue(int value) {
        _valueText.SetText($"{_prefix}{value}{_unit}");
        _fameIcon.X = ValueX + (int)_valueText.TextWidth + 5;
    }

    public void SetTooltip(string text) {
        AddChild(new ColorRect(new ColorRectConfig { X = NameRight, Width = ValueX - NameRight, Height = Height, Alpha = 0 })); // the gap between the texts
        AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(_tooltip = new TextTooltip(text, TooltipWidth)));
        AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(_tooltip));
        AddEventListener(Event.RemovedFromStage, () => TooltipManager.RemoveTooltip(_tooltip));
    }

    private SimpleText AddText(string text, int x, int fontSize, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));
}
