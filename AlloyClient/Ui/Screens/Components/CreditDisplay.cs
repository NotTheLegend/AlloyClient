using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Data;
using AlloyClient.Utils;

namespace AlloyClient.Ui.Screens.Components;

public sealed class CreditDisplay : Container {

    private const int IconSize = 24;
    private const int Gap = 10;

    private readonly SimpleText _gold;
    private readonly SimpleText _fame;
    private readonly ObjectRect _fameIcon;

    public CreditDisplay() {
        AddIcon(0xE1).X = -IconSize;
        _gold = AddText();
        _gold.X = -IconSize - 2;
        _fameIcon = AddIcon(0xE0);
        _fame = AddText();
        Update();
    }

    public void Update() {
        if (!GlobalData.TryGet<AccountData>(out var account)) {
            return;
        }

        _gold.SetText($"{account.Stats.Credits}");
        _fame.SetText($"{account.Stats.Fame}");
        _fameIcon.X = _gold.X - _gold.Width - Gap - IconSize;
        _fame.X = _fameIcon.X - 2;
    }

    private SimpleText AddText() => AddChild(new SimpleText(new TextConfig { FontSize = 20, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.TopRight }));

    private ObjectRect AddIcon(int index) => AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas("lofiObj3", index), Width = IconSize, Height = IconSize }));
}