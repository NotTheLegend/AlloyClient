using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class ClassDetails : UiContainer {

    public const int PanelWidth = 390;

    private const int Margin = 34;
    private const int InnerWidth = PanelWidth - Margin * 2;
    private const int BarHeight = 5;
    private const float EquipmentScale = 0.73f;
    private const uint FameColor = 0xEACC6C;
    private const uint LabelColor = 0xB3B3B3;

    private readonly ClassSprite _character;
    private readonly SimpleText _name;
    private readonly SimpleText _level;
    private readonly StarsView _stars;
    private readonly SimpleText _fame;
    private readonly ColorRect _nextStarBar;
    private readonly SimpleText _description;
    private readonly StatSpread _stats;
    private EquippedGrid _equipment;

    public ClassDetails() {
        AddChild(new CutEdgePanel(NewCharacterScreen.PanelColor, NewCharacterScreen.OutlineColor, 3, 20, new DropShadow(8))).Resize(PanelWidth, NewCharacterScreen.PanelHeight);
        AddChild(new CutEdgeRect(new CutEdgeConfig { X = 16, Y = 16, Width = PanelWidth - 32, Height = 206, CutX = 14, CutY = 14, Cuts = CutEdges.Top, Color = Color.RGB(NewCharacterScreen.BoxColor) }));

        _character = AddChild(new ClassSprite(Const.DefaultClass, 120, 5, 150));
        _name = AddText("", PanelWidth / 2, 140, 34, 0xFFFFFF);
        _name.Anchor = UiAnchor.TopMiddle;

        _stars = AddChild(new StarsView());
        _stars.X = (PanelWidth - _stars.Width) / 2;
        _stars.Y = 183;
        AddChild(new ColorRect(new ColorRectConfig { X = Margin, Y = 210, Width = InnerWidth, Height = BarHeight, Color = Color.RGB(0x282828) }));
        _nextStarBar = AddChild(new ColorRect(new ColorRectConfig { X = Margin, Y = 210, Color = Color.RGB(FameColor) }));

        AddText("Highest level achieved", Margin, 229, 15, LabelColor);
        _level = AddText("", PanelWidth - Margin, 229, 15, 0xFFFFFF);
        _level.Anchor = UiAnchor.TopRight;
        AddText("Highest fame achieved", Margin, 249, 15, LabelColor);
        _fame = AddText("", PanelWidth - Margin - 22, 249, 15, FameColor);
        _fame.Anchor = UiAnchor.TopRight;
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE0), X = PanelWidth - Margin - 20, Y = 246, Width = 22, Height = 22 }));

        _description = AddChild(new SimpleText(new TextConfig {
            X = PanelWidth / 2, Y = 274, FontSize = 16, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = 336, Layout = new TextLayout(TextAlign.Center), Anchor = UiAnchor.TopMiddle
        }));

        AddText("Starts with", Margin, 330, 16, 0xFFFFFF);

        _stats = AddChild(new StatSpread(InnerWidth));
        _stats.X = Margin;
        _stats.Y = 366;
    }

    public void SetClass(ushort classType) {
        var properties = ObjectLibrary.TypeToObjectProps[classType];
        _name.SetText(properties.ObjectId);
        _description.SetText(properties.Description.Trim());
        _stats.SetClass(classType);

        var fame = ClassUtils.GetBestFame(classType);
        var nextFame = FameUtils.NextStarFame(fame, 0);
        _level.SetText($"{ClassUtils.GetBestLevel(classType)}");
        _stars.SetStars(FameUtils.FameToStar(fame));
        _fame.SetText($"{fame}");
        _nextStarBar.Resize(nextFame == -1 ? InnerWidth : InnerWidth * fame / nextFame, BarHeight);

        if (_equipment != null) {
            RemoveChild(_equipment);
        }

        var items = properties.Equipment.Take(4).Select(type => ObjectLibrary.GetItem(type ?? 0)).ToArray();
        _equipment = AddChild(new EquippedGrid(items, properties.SlotTypes));
        _equipment.Scale = new Vector2(EquipmentScale);
        _equipment.X = PanelWidth - Margin - _equipment.Width;
        _equipment.Y = 320;
    }

    public void SetCharacter(ushort type) => _character.SetType(type);

    protected override void OnAddedToStage() => _character.Walk();

    private SimpleText AddText(string text, int x, int y, int fontSize, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = y, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));
}