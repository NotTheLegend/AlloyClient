using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Ui.Components.Elements;

namespace AlloyClient.Ui.Screens.Components;

/// <summary> The stars and guild of the account that's logged in </summary>
public sealed class RankOverlay : Container {

    private readonly RankView _rank = new();
    private AccountData _account;

    public RankOverlay() {
        AddChild(_rank);
        _rank.Visible = false;
        Refresh();
        AddEventListener(Event.AddedToStage, () => AddEventListener(Event.EnterFrame, Refresh)); // logging in or out doesn't always change the screen
        AddEventListener(Event.RemovedFromStage, () => RemoveEventListener(Event.EnterFrame, Refresh));
    }

    private void Refresh() {
        var account = GlobalData.Contains<LoginData>() ? GlobalData.Get<AccountData>() : null;
        if (account == _account) {
            return;
        }

        _account = account;
        _rank.Visible = account != null;
        if (account != null) {
            _rank.Update(ClassUtils.GetStarCount(), account.GuildName, account.GuildRank);
        }
    }
}
