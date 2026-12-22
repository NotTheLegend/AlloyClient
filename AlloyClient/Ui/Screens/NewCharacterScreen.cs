using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Game;
using AlloyClient.Screens;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Ui.Screens.Components;

namespace AlloyClient.Ui.Screens;

public class NewCharacterScreen : ScreenBase {

    public const uint BoxColor = 0x535353;
    private const uint PanelColor = 0x363636;
    private const uint OutlineColor = 0x676767;

    private const int Padding = 26;
    private const int BoxWidth = 780;
    public const int BoxCut = 12;
    private const int PanelWidth = BoxWidth + Padding * 2;
    private const int PanelHeight = 580;
    private static readonly float PanelCut = BoxCut + Padding * (2 - MathF.Sqrt(2));

    private readonly Container _content = new();
    private readonly ClassCarousel _classes = new(BoxWidth, Const.DefaultClass);
    private readonly SkinList _skins = new(BoxWidth);
    private readonly ClassDetails _details = new(BoxWidth);
    private readonly MenuBarButton _createButton;
    private readonly MenuBarButton _backButton;
    private readonly TextTooltip _noSlotsTooltip = new("You don't have any free character slots.", 400);

    private static bool HasFreeSlot => !GlobalData.TryGet<CharacterListData>(out var list) || list.Characters.Length < list.MaxNumChars;

    public NewCharacterScreen() {
        AddChild(_content);
        _content.AddChild(new CutEdgePanel(PanelColor, OutlineColor, 3, PanelCut, 12)).Resize(PanelWidth, PanelHeight);

        _classes.X = Padding;
        _classes.Y = Padding;
        _classes.AddEventListener(Event.Changed, OnClassChange);
        _content.AddChild(_classes);

        _skins.X = Padding;
        _skins.Y = _classes.Y + ClassCarousel.CarouselHeight + 22;
        _skins.AddEventListener(Event.Changed, OnSkinChange);
        _content.AddChild(_skins);

        _details.X = Padding;
        _details.Y = PanelHeight - Padding - ClassDetails.DetailsHeight;
        _content.AddChild(_details);

        _createButton = new MenuBarButton("create", 42, OnCreate);
        _createButton.Anchor = UiAnchor.Middle;
        _createButton.X = PanelWidth / 2;
        _createButton.Y = _details.Y + 202;
        _createButton.AddEventListener(MouseEvent.MouseOver, () => {
            if (!HasFreeSlot) {
                TooltipManager.AddTooltip(_noSlotsTooltip);
            }
        });
        _createButton.AddEventListener(MouseEvent.MouseOut, () => TooltipManager.RemoveTooltip(_noSlotsTooltip));
        _content.AddChild(_createButton);

        OnClassChange();

        _backButton = new MenuBarButton("back", 55, () => ScreenManager.FadeTo(new CharacterListScreen()));
        _backButton.Anchor = UiAnchor.Middle;
        AddChild(_backButton);
    }

    private void OnClassChange() {
        _details.SetClass(_classes.SelectedType);
        _skins.SetClass(_classes.SelectedType);
    }

    private void OnSkinChange() {
        _details.SetCharacter(_skins.FocusedType);
        _createButton.SetState(HasFreeSlot && _skins.CanUseSelected);
    }

    private void OnCreate() {
        GlobalData.CharacterType = _classes.SelectedType;
        GlobalData.SkinType = _skins.SelectedSkin;
        ScreenManager.FadeToScreen(new GameScreen(), Easing.SineInOut, 1000);
    }

    protected override void OnResize(ResizeEvent args) {
        var scale = Stage.ScreenScale;

        _content.Scale = scale;
        _content.X = (Stage.StageWidth - (int)(PanelWidth * scale.X)) / 2;
        _content.Y = (Stage.StageHeight - (int)(PanelHeight * scale.Y)) / 2 - (int)(20 * scale.Y);

        _backButton.Scale = scale;
        _backButton.X = Stage.StageWidth / 2;
        _backButton.Y = Stage.StageHeight - (int)(50 * scale.Y);

        base.OnResize(args);
    }
}