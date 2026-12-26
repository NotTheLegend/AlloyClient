using System.Linq;
using System.Threading.Tasks;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Screens.Components;

namespace AlloyClient.Ui.Screens;

public class CharacterListScreen : ScreenBase {

    private const int ContentWidth = 1067;
    private const int LineY = 100;
    private const int LineSize = 3;
    private const int TitleY = LineY - 29; // no bottom anchor, the y in Graveyard would move it up
    private const int TitleSize = 24;
    private const uint TitleColor = 0xB3B3B3;
    private const int ContentY = LineY + LineSize;
    private const int FooterHeight = 85;
    private const int CharactersX = 24;
    private const int DividerX = 621;
    private const int NewsX = 637;
    private const int ScrollbarSpace = 22;
    private const int Padding = 8;
    private const int RowGap = 5;
    private const int TabGap = 30;
    private const int DeathX = 16;

    private const int PlayFontSize = 55;
    private const int FontSize = 35;
    private const int ButtonY = -50;
    private const int ButtonGap = 50;

    private readonly ColorRect _line = new(new ColorRectConfig { Y = LineY, Height = LineSize, Color = Color.RGB(0x545454) });
    private readonly ColorRect _divider = new(new ColorRectConfig { X = DividerX, Y = ContentY, Width = LineSize, Color = Color.RGB(0x545454) });
    private readonly Container _content = new();
    private readonly MenuBarButton _play;
    private readonly TextButton _charactersTab;
    private readonly TextButton _graveyardTab;
    private readonly ScrollableContainerV _characters;
    private readonly ScrollableContainerV _graveyard;
    private readonly NewsList _news;
    private readonly SimpleText _name;
    private readonly CreditDisplay _credits = new();
    private readonly Container _buttons = new();

    private static SavedCharacter[] SortedCharacters => !GlobalData.TryGet<CharacterListData>(out var list) ? [] : list.Characters
        .OrderByDescending(character => character.Id == Settings.LastCharacterId).ThenByDescending(character => character.Experience).ToArray();

    public CharacterListScreen() {
        AddChild(_line);
        AddChild(_content);
        _content.AddChild(_divider);
        _charactersTab = AddTab("Characters", CharactersX + 21, false);
        _graveyardTab = AddTab("Graveyard", _charactersTab.X + _charactersTab.Width + TabGap, true);
        _content.AddChild(new SimpleText(new TextConfig { Text = "News", X = NewsX + 20, Y = TitleY, FontSize = TitleSize, FontType = FontType.Bold, Color = Color.RGB(TitleColor), GlowStyle = new GlowStyle(Color.Black, 3) }));

        var listConfig = new ScrollableContainerConfig { X = CharactersX, Y = ContentY, Width = CharacterRow.RowWidth + ScrollbarSpace, Padding = Padding };
        _characters = _content.AddChild(new ScrollableContainerV(listConfig));
        _graveyard = _content.AddChild(new ScrollableContainerV(listConfig));
        _news = _content.AddChild(new NewsList(new ScrollableContainerConfig { X = NewsX, Y = ContentY, Width = NewsList.ListWidth + ScrollbarSpace, Padding = Padding }));

        _name = AddChild(new SimpleText(new TextConfig { FontSize = 29, FontType = FontType.Bold, Color = Color.RGB(TitleColor), GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle }));
        AddChild(_credits);

        AddChild(_buttons);
        _play = AddButton(new MenuBarButton("play", PlayFontSize, OnPlay, true), UiAnchor.Middle, 0);
        AddButton(new MenuBarButton("back", FontSize, OnCancel), UiAnchor.MiddleRight, -_play.Width / 2 - ButtonGap);
        AddButton(new MenuBarButton("classes", FontSize, OpenClasses), UiAnchor.MiddleLeft, _play.Width / 2 + ButtonGap);

        OpenTab(false);
        ShowData();
        ShowNews();
    }

    // Not while the last screen is still fading out, the game server could be saving our progress
    protected override void OnAddedToStage() {
        AddEventListener(AppRequests.GetCharList(), () => {
            if (Stage == null) {
                return;
            }

            ShowData();
            ShowNews();
            CheckForAppFailure();
        });
    }

    // The open one can't be clicked
    private TextButton AddTab(string text, int x, bool graveyard) => _content.AddChild(new TextButton(new TextButtonConfig {
        Text = text, X = x, Y = TitleY, FontSize = TitleSize, ActiveColor = TitleColor, InactiveColor = 0xFFFFFF, GlowStyle = new GlowStyle(Color.Black, 3), OnClicked = () => OpenTab(graveyard)
    }));

    private void OpenTab(bool graveyard) {
        _characters.Visible = !graveyard;
        _graveyard.Visible = graveyard;
        _charactersTab.SetState(graveyard);
        _graveyardTab.SetState(!graveyard);
    }

    private MenuBarButton AddButton(MenuBarButton button, UiAnchor anchor, int x) {
        button.Anchor = anchor;
        button.X = x;
        button.Y = ButtonY;
        return _buttons.AddChild(button);
    }

    private void ShowData() {
        if (GlobalData.TryGet<AccountData>(out var account)) {
            _name.SetText(account.Name);
        }

        _credits.Update();
        ShowCharacters();
    }

    private void ShowNews() {
        if (GlobalData.TryGet<NewsData>(out var news) && GlobalData.TryGet<AccountData>(out var account)) {
            _news.SetNews(news.NewsList);
            ShowDeaths(news.Deaths, account.AccountId);
        }
    }

    private void ShowDeaths(NewsItem[] deaths, int accountId) {
        _graveyard.Content.RemoveChildren();
        if (deaths.Length == 0) {
            _graveyard.Content.AddChild(new SimpleText(new TextConfig { Text = "No deaths yet", X = DeathX, Y = 5, FontSize = TitleSize, Color = Color.RGB(TitleColor), GlowStyle = new GlowStyle(Color.Black, 3) }));
        }

        var y = 0;
        foreach (var death in deaths) {
            var line = _graveyard.Content.AddChild(new NewsLine(death, CharacterRow.RowWidth - DeathX));
            line.X = DeathX;
            line.Y = y;
            line.AddEventListener(MouseEvent.LeftClick, () => ScreenManager.FadeTo(new FameScreen(accountId, death.DeadCharId, this)));
            y += line.Height + RowGap;
        }
    }

    private void ShowCharacters() {
        _characters.Content.RemoveChildren();
        if (!GlobalData.TryGet<CharacterListData>(out var list)) {
            return;
        }

        foreach (var character in SortedCharacters) {
            var row = AddRow(new SavedCharacterRow(character), () => Play(character));
            row.AddEventListener(SavedCharacterRow.DeleteEvent, () => ConfirmDelete(row));
        }

        for (var i = list.Characters.Length; i < list.MaxNumChars; i++) {
            AddRow(new NewCharacterRow(), OpenClasses);
        }

        var buyRow = new BuySlotRow(list.MaxNumChars + 1, list.CharSlotCost);
        AddRow(buyRow, () => BuySlot(buyRow, list.CharSlotCost));
    }

    private T AddRow<T>(T row, Action onClick) where T : CharacterRow {
        row.Y = _characters.Content.NumChildren * (CharacterRow.RowHeight + RowGap);
        row.AddEventListener(MouseEvent.LeftClick, onClick);
        return _characters.Content.AddChild(row);
    }

    private void OnPlay() {
        var characters = SortedCharacters;
        if (characters.Length == 0) {
            OpenClasses();
        } else {
            Play(characters[0]);
        }
    }

    private static void Play(SavedCharacter character) {
        if (ServerListData.GetAvailable().Length == 0) {
            DialogManager.Enqueue(new Dialog("Oryx Sleeping", "Realm of the Mad God is currently offline.", new DialogOption("Ok")));
            return;
        }

        Settings.LastCharacterId.Set(character.Id);
        GlobalData.SelectedCharacterId = character.Id;
        ScreenManager.FadeToScreen(new GameScreen(), Easing.SineInOut, 1000);
    }

    public override DisplayObject MainTarget => _play;

    public override void OnCancel() => ScreenManager.FadeTo(new TitleScreen());

    private static void OpenClasses() => ScreenManager.FadeTo(new NewCharacterScreen());

    private void ConfirmDelete(SavedCharacterRow row) {
        var className = ObjectLibrary.TypeToObjectProps[row.Character.ObjectType].DisplayName;
        DialogManager.Enqueue(new Dialog("Verify Deletion", $"Are you really sure you want to delete {_name.Text} the {className}?", new DialogOption("Delete", () => {
            row.SetStatus("deleting...");
            Change(() => AppRequests.DeleteCharacter(row.Character.Id), "Unable to delete character");
        }), new DialogOption("Cancel")));
    }

    private void BuySlot(BuySlotRow row, int price) {
        if (GlobalData.TryGet<AccountData>(out var account) && account.Stats.Fame < price) {
            DialogManager.Enqueue(new Dialog("Not Enough Fame", "You do not have enough fame for another character slot.", new DialogOption("Ok")));
            return;
        }

        row.SetStatus("purchasing...");
        Change(AppRequests.PurchaseCharSlot, "Unable to complete character slot purchase");
    }

    private void Change(Func<Task<AppResponse>> request, string error) {
        if (!_characters.Content.MouseChildren) { // one at a time, two clicks can come in the same frame
            return;
        }

        _characters.Content.MouseChildren = false;
        AddEventListener(request(), response => {
            _characters.Content.MouseChildren = true;
            ShowData();
            if (!response.Success) {
                GlobalData.Remove<AppRequestFailedFlag>();
                DialogManager.Enqueue(new Dialog("Error", $"{error}: {response.Message}", new DialogOption("Ok")));
            }
        });
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;
        var height = (int)(args.Height / scale.Y) - ContentY - FooterHeight;

        _line.Resize(args.Width, (int)(LineSize * scale.Y));
        _line.Y = (int)(LineY * scale.Y);

        _content.Scale = scale;
        _content.X = (args.Width - (int)(ContentWidth * scale.X)) / 2;
        _divider.Resize(LineSize, height);
        _characters.Resize(_characters.ViewWidth, height);
        _graveyard.Resize(_graveyard.ViewWidth, height);
        _news.Resize(_news.ViewWidth, height);

        _name.Scale = scale;
        _name.X = args.Width / 2;
        _name.Y = (int)(48 * scale.Y);

        _credits.Scale = scale;
        _credits.X = args.Width - (int)(10 * scale.X);
        _credits.Y = (int)(42 * scale.Y);

        _buttons.Scale = scale;
        _buttons.X = args.Width / 2;
        _buttons.Y = args.Height;

        base.OnResize(args);
    }

    private static void CheckForAppFailure() {
        if (GlobalData.TryRemove<AppRequestFailedFlag>(out var data)) {
            DialogManager.Enqueue(new RetryLoadDialog(data.Message));
        }
    }
}