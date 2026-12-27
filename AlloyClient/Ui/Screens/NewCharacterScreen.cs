using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Graphics;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Ui.Screens.Components;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens;

/// <summary>First all classes, then the details and skins of the one you picked</summary>
public class NewCharacterScreen : ScreenBase {

    public const uint BoxColor = 0x535353;
    public const uint PanelColor = 0x363636;
    public const uint OutlineColor = 0x676767;

    public const int SideMargin = 65;
    public const int PanelHeight = 548;
    public const int PanelGap = 16;
    private const int PanelY = 70;
    private const int FadeTime = 200;

    private readonly Container _content = new();
    private readonly ClassList _classes = new();
    private readonly Container _classPage = new(new ContainerConfig { X = SideMargin, Y = PanelY });
    private readonly ClassDetails _details = new();
    private readonly SkinList _skins = new();
    private readonly MenuBarButton _createButton;
    private readonly MenuBarButton _backButton;
    private readonly Container _goldCorner = new(); // stays under the login info
    private readonly SimpleText _gold;
    private DisplayObject _focusedClass; // while its page is open
    private readonly TextTooltip _noSlotsTooltip = new("You don't have any free character slots.", 400);

    private static bool HasFreeSlot => !GlobalData.TryGet<CharacterListData>(out var list) || list.Characters.Length < list.MaxNumChars;

    public NewCharacterScreen() {
        AddChild(_content);

        _classes.AddEventListener(ClassList.SelectEvent, OnClassSelect);
        _classes.AddEventListener(Event.Changed, UpdateGold);
        _content.AddChild(_classes);

        _classPage.Visible = false;
        _content.AddChild(_classPage);
        _classPage.AddChild(_details);

        var skinPanel = _classPage.AddChild(new CutEdgePanel(PanelColor, OutlineColor, 3, 20, 6));
        skinPanel.X = _skins.X = ClassDetails.PanelWidth + PanelGap;
        skinPanel.Resize(SkinList.PanelWidth, PanelHeight);
        _skins.AddEventListener(Event.Changed, OnSkinChange);
        _classPage.AddChild(_skins);

        _createButton = new MenuBarButton("create", 52, OnCreate);
        _createButton.Anchor = UiAnchor.Middle;
        _createButton.X = Settings.DefaultScreenWidth / 2 - SideMargin;
        _createButton.AddEventListener(MouseEvent.MouseOver, () => {
            if (!HasFreeSlot) {
                TooltipManager.AddTooltip(_noSlotsTooltip);
            }
        });
        _createButton.AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(_noSlotsTooltip));
        _classPage.AddChild(_createButton);

        _backButton = _content.AddChild(new MenuBarButton("back", 30, OnBack));
        _backButton.Anchor = UiAnchor.MiddleLeft;
        _backButton.X = SideMargin;

        AddChild(_goldCorner);
        _gold = _goldCorner.AddChild(new SimpleText(new TextConfig { X = -36, Y = 40, FontSize = 18, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.TopRight }));
        _goldCorner.AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE1), X = -34, Y = 39, Width = 22, Height = 22 }));
        UpdateGold();
    }

    private void UpdateGold() => _gold.SetText($"{(GlobalData.TryGet<AccountData>(out var account) ? account.Stats.Credits : 0)}");

    private void OnClassSelect() {
        _details.SetClass(_classes.SelectedType);
        _skins.SetClass(_classes.SelectedType);
        _focusedClass = Stage.Focus;
        ShowPage(_classPage, _classes, _createButton);
    }

    private void OnSkinChange() {
        _details.SetCharacter(_skins.FocusedType);
        _createButton.SetState(HasFreeSlot && _skins.CanUseSelected);
        UpdateGold();
    }

    private void OnCreate() {
        GlobalData.CharacterType = _classes.SelectedType;
        GlobalData.SkinType = _skins.SelectedSkin;
        ScreenManager.FadeToScreen(new GameScreen(), Easing.SineInOut, 1000);
    }

    public override DisplayObject MainTarget => _classes; // the first one

    public override void OnCancel() => OnBack();

    private void OnBack() {
        if (_classPage.Visible) {
            ShowPage(_classes, _classPage, _focusedClass ?? _classes);
        } else {
            ScreenManager.FadeTo(new CharacterListScreen());
        }
    }

    private void ShowPage(Container page, Container previous, DisplayObject mainTarget) {
        previous.Visible = false;
        page.Visible = true;
        page.Alpha = 0;
        GTween.Add(Tween.New(page, Easing.SineInOut, FadeTime, 1f, EaseType.Alpha));

        if (Stage.IsFocusVisible && !Stage.ShowFocus(mainTarget)) { // create can be disabled
            Stage.ShowFocus(page);
        }
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;

        _content.Scale = scale;
        _content.X = (Stage.StageWidth - (int)(Settings.DefaultScreenWidth * scale.X)) / 2;
        _content.Y = (Stage.StageHeight - (int)(Settings.DefaultScreenHeight * scale.Y)) / 2;
        _backButton.Y = (int)((Stage.StageHeight - _content.Y) / scale.Y) - MenuBar.CenterY; // the bar stays at the bottom in tall windows
        _createButton.Y = _backButton.Y - PanelY;
        _goldCorner.Scale = scale;
        _goldCorner.X = Stage.StageWidth;

        base.OnResize(args);
    }
}