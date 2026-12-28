using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.AppEngine;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Display;
using AlloyClient.Ui.Components.Buttons;
using AlloyClient.Ui.Components.Dialogs;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Components.Tooltips;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class ClassCard : Sprite {

    public const int CardWidth = 154;
    public const int CardHeight = 236;

    private const uint HoverColor = 0x464646;
    private const uint SelectedColor = 0xFFFF8F;
    private const uint DimColor = 0xB3B3B3;
    private const uint DoneColor = 0x55FF55;

    public static readonly ColorTransform LockedSprite = new(0.3f, 0.3f, 0.3f, 1f);

    public readonly ushort Type;

    public bool Unlocked { get; private set; }

    private readonly CutEdgePanel _panel = new(NewCharacterScreen.PanelColor, NewCharacterScreen.OutlineColor, 3, 14, new DropShadow(8));
    private readonly ClassSprite _sprite;
    private readonly SimpleText _name;
    private readonly Container _info = new();
    private ClassTooltip _tooltip;

    public ClassCard(ushort type) {
        Type = type;
        AddChild(_panel).Resize(CardWidth, CardHeight);
        AddChild(new CutEdgeRect(new CutEdgeConfig { X = 10, Y = 10, Width = CardWidth - 20, Height = 122, CutX = 9, CutY = 9, Cuts = CutEdges.Top, Color = Color.RGB(NewCharacterScreen.BoxColor) }));
        _sprite = AddChild(new ClassSprite(type, 17, 11, 120));
        _name = AddChild(new SimpleText(new TextConfig {
            Text = ObjectLibrary.TypeToObjectProps[type].ObjectId, X = CardWidth / 2, FontSize = 20, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.TopMiddle
        }));
        AddChild(_info);
        Update();

        AddEventListener(MouseEvent.MouseOver, () => {
            SetOver(true);
            ShowTooltip();
        });
        AddEventListener(MouseEvent.MouseOut, () => {
            SetOver(false);
            HideTooltip();
        });
        AddEventListener(Event.RemovedFromStage, HideTooltip);
    }

    private void Update() {
        TabEnabled = Unlocked = ClassUtils.IsUnlocked(Type);
        MouseChildren = !Unlocked; // only the buy button of a locked one can be clicked
        _sprite.ColorTransformation = Unlocked ? Transforms.Default : LockedSprite;
        _name.SetColor(Unlocked ? Color.White : Color.RGB(DimColor));
        _name.Y = Unlocked ? 151 : 137; // a locked one needs the room below

        _info.RemoveChildren();
        if (Unlocked) {
            AddStars();
        } else {
            AddRequirements();
        }
    }

    private void AddStars() {
        var stars = _info.AddChild(new StarsView());
        stars.X = (CardWidth - stars.Width) / 2;
        stars.Y = 180;
        stars.SetStars(FameUtils.FameToStar(ClassUtils.GetBestFame(Type)));
    }

    private void AddRequirements() {
        _info.AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiInterfaceBig", 0, 3), X = 16, Y = 16, Width = 24, Height = 24 }));

        var properties = ObjectLibrary.TypeToClassProps[Type];
        var y = 164;
        foreach (var requirement in properties.UnlockLevels) {
            var level = Math.Min(ClassUtils.GetBestLevel(requirement.ClassType), requirement.Level);
            AddText(ObjectLibrary.TypeToObjectProps[requirement.ClassType].ObjectId, 12, y, 14, DimColor);
            AddText($"{level}/{requirement.Level}", CardWidth - 12, y, 14, level == requirement.Level ? DoneColor : 0xFFFFFF).Anchor = UiAnchor.TopRight;
            y += 18;
        }

        var button = _info.AddChild(new BuyButton("Buy for", 15, properties.UnlockCost, Currency.Gold));
        button.X = (CardWidth - button.Width) / 2;
        button.Y = 203;
        button.AddEventListener(MouseEvent.LeftClick, () => Purchase(button, properties.UnlockCost));
    }

    private SimpleText AddText(string text, int x, int y, int fontSize, uint color) => _info.AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = y, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));

    private void SetOver(bool over) {
        if (over && Unlocked) {
            _panel.SetColors(HoverColor, SelectedColor);
            _sprite.Walk();
        } else {
            _panel.SetColors(NewCharacterScreen.PanelColor, NewCharacterScreen.OutlineColor);
            _sprite.Stand();
        }
    }

    private void ShowTooltip() => TooltipManager.AddTooltip(_tooltip = new ClassTooltip(Type));

    private void HideTooltip() {
        if (_tooltip != null) {
            TooltipManager.RemoveTooltip(_tooltip);
            _tooltip = null;
        }
    }

    private void Purchase(BuyButton button, int price) {
        if (GlobalData.TryGet<AccountData>(out var account) && account.Stats.Credits < price) {
            DialogManager.Enqueue(new Dialog("Not Enough Gold", "You do not have enough gold for this class.", new DialogOption("Ok")));
            return;
        }

        _info.RemoveChild(button);
        AddText("purchasing...", CardWidth / 2, 204, 15, DimColor).Anchor = UiAnchor.TopMiddle;

        AddEventListener(AppRequests.PurchaseClass(Type), response => {
            Update();
            DispatchEvent(new Event(Event.Changed));
            if (_tooltip != null) {
                ShowTooltip(); // it has other text once the class is unlocked
            }

            if (!response.Success) {
                GlobalData.Remove<AppRequestFailedFlag>();
                DialogManager.Enqueue(new Dialog("Purchase Error", response.Message, new DialogOption("Ok")));
            }
        });
    }
}