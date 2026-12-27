using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Tooltips;

namespace AlloyClient.Ui.Components.Elements;

/// <summary> Our own stars and guild, for the top left of the screen </summary>
public sealed class RankView : Container {

    private const int Gap = 12;

    private int _stars = -1;
    private string _guildName;
    private int _guildRank;
    private RankTooltip _tooltip;

    public RankView() => AddEventListener(Event.RemovedFromStage, HideTooltip);

    public void Update(int stars, string guildName, int guildRank) {
        if (stars == _stars && guildName == _guildName && guildRank == _guildRank) {
            return;
        }

        _stars = stars;
        _guildName = guildName;
        _guildRank = guildRank;
        HideTooltip();
        RemoveChildren();

        var rank = AddChild(new RankText(stars));
        rank.MouseEnabled = true;
        rank.AddEventListener(MouseEvent.MouseOver, () => TooltipManager.AddTooltip(_tooltip = new RankTooltip(stars)));
        rank.AddEventListener(MouseEvent.MouseOut, HideTooltip);

        if (!string.IsNullOrEmpty(guildName)) {
            AddChild(new GuildText(guildName, guildRank)).X = rank.Width + Gap;
        }
    }

    private void HideTooltip() => TooltipManager.RemoveTooltip(_tooltip);
}
