using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> How far you got with a class, and the fame for its next star </summary>
public sealed class ClassQuestText : Container {

    private const int Gap = 4;

    public ClassQuestText(ushort classType) {
        var fame = ClassUtils.GetBestFame(classType);
        var quests = AddText($"{FameUtils.FameToStar(fame)} of {FameUtils.StarFameRequirements.Length} Class Quests Completed\nBest Level Achieved: {ClassUtils.GetBestLevel(classType)}\nBest Fame Achieved: {fame}", 16, 0x5EB531);

        var nextFame = FameUtils.NextStarFame(fame, 0);
        if (nextFame > 0) {
            AddText($"Next Goal: Earn {nextFame} Fame\n  with a {ObjectLibrary.TypeToObjectProps[classType].DisplayName}", 15, 0xFC8642).Y = quests.Height + Gap;
        }
    }

    private SimpleText AddText(string text, int fontSize, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, FontSize = fontSize, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 2)
    }));
}
