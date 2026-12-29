using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;

namespace AlloyClient.Game.Components;

/// <summary> A tip over the map for some seconds after entering a dungeon or realm </summary>
public sealed class ProTipView : Sprite {

    private const int TextWidth = 700;
    private const int ShownMs = 5000;
    private const int FadeMs = 5000;

    private static readonly string[] Tips = [
        "Go back to the Nexus when you're in trouble. Dead characters don't come back!",
        "Lock the players you like to play with, their arrows will always show you where they are.",
        "Items with 2, 3 or all of the pieces of their set equipped give you more stats.",
        "Health and magic potions have their own keys, you can change them in the options.",
        "Everyone who hits a boss enough gets their own loot, you don't have to be the last one to hit it.",
        "White bags have the rarest items. Don't leave before looking at what's inside!",
        "Defense takes the same off every shot, so it's worth more against lots of weak ones.",
        "Shots that ignore defense show their damage in purple, move away from those first.",
        "Walk in circles around enemies. Most of them aim at where you are, not at where you'll be.",
        "Your quest's arrow always points at something worth killing for your level.",
        "Use the Vault to keep your best items. Whatever your character carries is lost when it dies.",
        "Teleporting to someone puts you wherever they are, even if that's in the middle of a fight.",
        "The difficulty is shown while a map loads. If it's all red, bring friends.",
        "Potions of life and mana raise your maximum HP and MP, all of the others raise the rest of your stats.",
        "Trade with other players in the Nexus, click on them to ask.",
        "Hold the Ctrl key and click on an item to move it between your inventory and your backpack.",
        "Some ground hurts you or slows you down, watch where you're standing.",
        "You can see how accurate your character is, and every dungeon it has completed, in the character stats.",
        "Hold Shift and use the mouse wheel to zoom out, you'll see more of what's around you."
    ];

    private static int _nextTip = -1;

    private readonly SimpleText _text;

    public ProTipView() {
        MouseEnabled = false;
        MouseChildren = false;
        Visible = false;
        _text = AddChild(new SimpleText(new TextConfig {
            FontSize = 20, FontType = FontType.Bold, MaxWidth = TextWidth, Layout = new TextLayout(TextAlign.Center), GlowStyle = new GlowStyle(Color.Black, 3)
        }));
        _text.X = -TextWidth / 2;
    }

    public void ShowNext() {
        if (_nextTip < 0) { // the first time
            Random.Shared.Shuffle(Tips);
            _nextTip = 0;
        }

        _text.SetText($"Tip: {Tips[_nextTip]}");
        _nextTip = (_nextTip + 1) % Tips.Length;
        Visible = true;
        GTween.FromTo(this, TweenProperty.Alpha, 1f, 1f, ShownMs, onDone: () => GTween.To(this, TweenProperty.Alpha, 0f, FadeMs, Easing.Linear, Hide));
    }

    public void Hide() => Visible = false;
}
