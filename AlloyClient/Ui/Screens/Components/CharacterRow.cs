using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public abstract class CharacterRow : Sprite {

    public const int RowWidth = 559;
    public const int RowHeight = 79;

    protected const int IconWidth = 77;
    private const int StarSize = 19;
    private const int TagLineY = 37;
    private const uint TagLineColor = 0xB3B3B3;

    private static readonly ColorTransform StarColor = new(0.7f, 0.7f, 0.7f, 1f);

    private readonly ColorRect _background;
    private readonly Container _tagLine = new();
    private readonly uint _color;
    private readonly uint _overColor;
    private int _over; // the mouse gets to the next child before it leaves the last one

    protected CharacterRow(uint color, uint overColor, string title) {
        _color = color;
        _overColor = overColor;
        TabEnabled = true;
        _background = AddChild(new ColorRect(new ColorRectConfig { Width = RowWidth, Height = RowHeight, Color = Color.RGB(color) }));
        AddChild(new SimpleText(new TextConfig { Text = title, X = IconWidth, Y = 7, FontSize = 24, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3) }));
        AddChild(_tagLine);

        AddEventListener(MouseEvent.MouseOver, () => ChangeOver(1));
        AddEventListener(MouseEvent.MouseOut, () => ChangeOver(-1));
    }
    
    public void SetStatus(string text) {
        _tagLine.RemoveChildren();
        AddTagLineText(text, IconWidth);
    }

    protected virtual void SetOver(bool over) => _background.SetColor(Color.RGB(over ? _overColor : _color));

    protected void AddQuest(string text) {
        var star = _tagLine.AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromUiAtlas("CharacterList/StarGraphic", 0, false), X = IconWidth, Y = TagLineY - 2, Width = StarSize, Height = StarSize }));
        star.ColorTransformation = StarColor;
        AddTagLineText(text, IconWidth + StarSize + 4);
    }

    private void AddTagLineText(string text, int x) => _tagLine.AddChild(new SimpleText(new TextConfig {
        Text = text, X = x, Y = TagLineY, FontSize = 19, Color = Color.RGB(TagLineColor), GlowStyle = new GlowStyle(Color.Black, 3)
    }));

    private void ChangeOver(int change) {
        _over += change;
        SetOver(_over > 0);
    }
}