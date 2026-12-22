using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;

namespace AlloyClient.Game.Components.Hud.Inventory;

public sealed class StatView : Sprite {

    private const uint TextColor = 0xB3B3B3;

    private readonly SimpleText _valueText;
    private readonly bool _redOnZero;

    private (int Stat, int Boost) _last = (-1, 0);

    public StatView(string name, bool redOnZero) {
        _redOnZero = redOnZero;

        var nameText = AddChild(new SimpleText(new TextConfig { Text = name, FontSize = 16, Color = Color.RGB(TextColor), Anchor = UiAnchor.MiddleLeft }));
        _valueText = AddChild(new SimpleText(new TextConfig { X = nameText.Width + 5, FontSize = 16, FontType = FontType.Bold, Anchor = UiAnchor.MiddleLeft }));
    }

    public void Update(int stat, int boost, int classMax) {
        if (_last == (stat, boost)) return;

        _last = (stat, boost);
        _valueText.SetText(stat + StatFormat.GetBoost(boost));
        _valueText.SetColor(StatFormat.GetColor(stat, boost, classMax, TextColor, _redOnZero));
    }
}
