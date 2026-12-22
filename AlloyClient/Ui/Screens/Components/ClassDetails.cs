using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Data;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Ui.Components;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class ClassDetails : UiContainer {

    public const int DetailsHeight = 236;

    private const int FontSize = 16;
    private const int StatsX = 200; // the titles end here
    private const int ValuesX = StatsX + 12;
    private const int DescriptionWidth = 250;
    private const int MiddleWidth = 172;
    private const int CharacterSize = 110;
    private const float EquipmentScale = 0.8f;
    private const int WalkFrameTime = 250;

    private readonly int _sideWidth; // left and right of the character
    private readonly int _rightX; // center of the right side

    private readonly StarsView _stars;
    private readonly SimpleText _level;
    private readonly SimpleText _fame;
    private readonly ObjectRect _fameIcon;
    private readonly SimpleText _nextGoalTitle;
    private readonly SimpleText _nextGoal;
    private readonly ObjectRect _character;
    private readonly SimpleText _name;
    private readonly SimpleText _description;
    private EquippedGrid _equipment;
    private AtlasData[] _frames;

    public ClassDetails(int width) {
        _sideWidth = (width - MiddleWidth) / 2;
        _rightX = width - _sideWidth / 2;
        AddChild(new CutEdgeRect(new CutEdgeConfig {
            Width = width, Height = DetailsHeight, CutX = NewCharacterScreen.BoxCut, CutY = NewCharacterScreen.BoxCut, Cuts = CutEdges.Bottom, Color = Color.RGB(NewCharacterScreen.BoxColor)
        }));

        AddTitle("Class Quests Completed", 48);
        AddTitle("Highest Level Achieved", 76);
        AddTitle("Most Fame Achieved", 104);

        _stars = AddChild(new StarsView());
        _stars.X = ValuesX;
        _stars.Y = 44;
        _level = AddText(ValuesX, 74, 18, 0xFFFFFF);
        _fame = AddText(ValuesX, 102, 18, 0xEACC6C);
        _fameIcon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE0), Y = 97, Width = 26, Height = 26 }));

        _nextGoalTitle = AddText(0, 142, FontSize, 0xFFFFFF);
        _nextGoalTitle.SetText("Next Goal:");
        _nextGoalTitle.X = (_sideWidth - _nextGoalTitle.Width) / 2;
        _nextGoal = AddChild(new SimpleText(new TextConfig { Y = 164, FontSize = FontSize, GlowStyle = new GlowStyle(Color.Black, 3) }));

        _character = AddChild(new ObjectRect(new ObjectRectConfig { X = width / 2, Y = 64, Width = CharacterSize, Height = CharacterSize, Anchor = UiAnchor.Middle }));

        _name = AddChild(new SimpleText(new TextConfig { X = width / 2, Y = 146, FontSize = 27, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle }));

        _description = AddChild(new SimpleText(new TextConfig {
            X = _rightX, Y = 44, FontSize = 18, GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = DescriptionWidth, Layout = new TextLayout(TextAlign.Center), Anchor = UiAnchor.TopMiddle
        }));
        var startsWith = AddText(0, 122, FontSize, 0xFFFFFF);
        startsWith.SetText("Starts with:");
        startsWith.X = _rightX - startsWith.Width / 2;
    }

    public void SetClass(ushort classType) {
        var properties = ObjectLibrary.TypeToObjectProps[classType];
        _name.SetText(properties.ObjectId);
        _description.SetText(properties.Description.Trim());
        SetStats(classType, properties.ObjectId);

        if (_equipment != null) {
            RemoveChild(_equipment);
        }

        var items = properties.Equipment.Take(4).Select(type => ObjectLibrary.GetItem(type ?? 0)).ToArray();
        _equipment = AddChild(new EquippedGrid(items, properties.SlotTypes));
        _equipment.Scale = new Vector2(EquipmentScale);
        _equipment.X = _rightX - _equipment.Width / 2;
        _equipment.Y = 146;
    }
    
    public void SetCharacter(ushort type) {
        _frames = ObjectLibrary.TypeToTextureData[type].AnimatedTextures.FaceDown;
        UpdateFrame();
    }

    private void SetStats(ushort classType, string name) {
        var stats = GlobalData.Get<AccountData>()?.Stats.ClassStats.FirstOrDefault(s => s.ObjectType == classType);
        var bestFame = stats?.BestFame ?? 0;

        _stars.SetStars(FameUtils.FameToStar(bestFame));
        _level.SetText($"{stats?.BestLevel ?? 0}");
        _fame.SetText($"{bestFame}");
        _fameIcon.X = _fame.X + _fame.Width + 2;

        var nextFame = FameUtils.NextStarFame(bestFame, 0);
        _nextGoalTitle.Visible = _nextGoal.Visible = nextFame != -1;
        _nextGoal.SetText($"Earn {nextFame} Fame with {("AEIOU".Contains(name[0]) ? "an" : "a")} {name}");
        _nextGoal.X = (_sideWidth - _nextGoal.Width) / 2;
    }

    private void AddTitle(string text, int y) {
        var title = AddText(0, y, FontSize, 0xFFFFFF);
        title.SetText(text);
        title.X = StatsX - title.Width;
    }

    private SimpleText AddText(int x, int y, int fontSize, uint color) => AddChild(new SimpleText(new TextConfig {
        X = x, Y = y, FontSize = fontSize, FontType = FontType.Bold, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 3)
    }));

    protected override void OnAddedToStage() => AddEventListener(Event.EnterFrame, UpdateFrame);

    protected override void OnRemovedFromStage() => RemoveEventListener(Event.EnterFrame, UpdateFrame);

    private void UpdateFrame() {
        var frame = 1 + (int)(Stage.GameTime.TotalMs / WalkFrameTime) % 2;
        _character.SetTexture(TextureHelper.Create(_frames[frame], TextureType.GameAtlas));
    }
}