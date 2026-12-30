using System.Linq;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Assets.Libraries;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Ui.Screens.Components;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Components.Tooltips;

public sealed class ClassTooltip : Tooltip {

    private const int Margin = 10;
    private const int TextWidth = 240;
    private const int PortraitSize = 40;
    private const int GoldSize = 20;
    private const uint TextColor = 0xB3B3B3;

    private int _y = Margin;

    public ClassTooltip(ushort classType) : base(0, 0) {
        var properties = ObjectLibrary.TypeToObjectProps[classType];
        var isUnlocked = ClassUtils.IsUnlocked(classType);
        var background = AddChild(new CutEdgePanel(0x363636, 0xFFFFFF, 1, 4, Shadow));

        var portrait = AddChild(new ObjectRect(new ObjectRectConfig {
            Texture = TextureHelper.Create(ObjectLibrary.TypeToTextureData[classType].AnimatedTextures.FaceRight[0], TextureType.GameAtlas), X = Margin, Y = _y, Width = PortraitSize, Height = PortraitSize
        }));
        portrait.ColorTransformation = isUnlocked ? Transforms.Default : ClassCard.LockedSprite;

        var name = AddText(properties.DisplayName, 18, FontType.Bold, TextColor);
        name.X += PortraitSize + 6;
        name.Y += 9;
        _y += PortraitSize + 6;

        AddNext(AddText(properties.Description.Trim(), 16, FontType.Normal, TextColor), 10);
        AddNext(AddChild(new ColorRect(new ColorRectConfig { Width = TextWidth, Height = 2, Color = Color.RGB(0x1C1C1C) })), 8);

        if (isUnlocked) {
            AddNext(AddChild(new ClassQuestText(classType)), 0);
        } else {
            AddRequirements(classType);
        }

        background.Resize(TextWidth + Margin * 2, _y + Margin);
    }

    private void AddRequirements(ushort classType) {
        var properties = ObjectLibrary.TypeToClassProps[classType];
        var missing = properties.UnlockLevels
            .Where(requirement => ClassUtils.GetBestLevel(requirement.ClassType) < requirement.Level)
            .Select(requirement => $"Reach Level {requirement.Level} with {ObjectLibrary.TypeToObjectProps[requirement.ClassType].DisplayName}");
        AddNext(AddText("To Unlock:", 16, FontType.Bold, TextColor), 4);
        AddNext(AddText(string.Join('\n', missing), 16, FontType.Normal, 0xFC8642), 4);

        var cost = AddText($"or buy now for {properties.UnlockCost}", 16, FontType.Normal, 0x00FF00);
        AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", 0xE1), X = Margin + cost.Width + 2, Y = _y + (cost.Height - GoldSize) / 2, Width = GoldSize, Height = GoldSize }));
        AddNext(cost, 0);
    }

    private SimpleText AddText(string text, int fontSize, FontType fontType, uint color) => AddChild(new SimpleText(new TextConfig {
        Text = text, X = Margin, Y = _y, FontSize = fontSize, FontType = fontType, Color = Color.RGB(color), GlowStyle = new GlowStyle(Color.Black, 2), MaxWidth = TextWidth
    }));

    private void AddNext(DisplayObject child, int gap) {
        child.X = Margin;
        child.Y = _y;
        _y += child.Height + gap;
    }
}
