using AlloyClient.Game;
using AlloyClient.Game.Components.Hud.Inventory;
using AlloyClient.Game.Objects;
using AlloyClient.Ui.Components.Elements;
using AlloyClient.Utils;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> An item's name and description, followed by <see cref="ItemStatsText"/> and <see cref="ItemUsageText"/> </summary>
public sealed class EquipmentToolTip : Tooltip {

    private const int ContentWidth = 276;
    private const int Padding = 8;
    private const int Gap = 6;
    private const int IconSize = 48;
    private const int TitleSize = 19;
    private const int TextSize = 17;

    private const uint TextColor = 0xB3B3B3;
    private const uint UnusableColor = 0xA7502F;

    private int _y = Padding;

    /// <param name="item"> The item to describe </param>
    /// <param name="isCompared"> If it's compared with the class and equipment of our player, false for what others have </param>
    /// <param name="owner"> Who has the item, null when it's only being shown </param>
    /// <param name="slotId"> Where the owner has it </param>
    public EquipmentToolTip(ItemDesc item, bool isCompared, Entity owner = null, int slotId = 0) : base(0, 0) {
        var player = isCompared ? Map.LocalPlayer : null;
        var isUsable = player == null || ItemUse.IsUsableBy(player, item);
        var background = AddChild(new CutEdgePanel(isUsable ? 0x363636u : 0x5C1D1Du, isUsable ? 0x9B9B9Bu : UnusableColor, 1, 4, Shadow));

        AddHeader(item, isUsable);
        AddText(RichText.Escape(item.Description));
        AddSection(ItemStatsText.Create(new ItemComparison(item, player)));
        AddSection(ItemSetText.Create(item, player));
        AddSection(ItemUsageText.Create(item, player, isCompared ? owner : null, slotId));

        background.Resize(ContentWidth + Padding * 2, _y - Gap + Padding);
    }

    private void AddHeader(ItemDesc item, bool isUsable) {
        var icon = AddChild(new ObjectRect(new ObjectRectConfig { Texture = TextureHelper.FromGameAtlas(item.ObjectType), X = Padding, Width = IconSize, Height = IconSize }));
        icon.SetItem(item);
        var tier = TierTag.IsShownFor(item) ? AddChild(new TierText(item)) : null;

        // Between the icon and the tier
        var titleX = Padding + IconSize + Gap;
        var right = Padding + ContentWidth - (tier == null ? 0 : tier.Width + Gap);
        var title = AddChild(new SimpleText(new TextConfig {
            Text = item.DisplayName, X = titleX, FontSize = TitleSize, FontType = FontType.Bold, Color = Color.RGB(isUsable ? 0xFFFFFF : UnusableColor),
            GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = right - titleX
        }));

        var height = Math.Max(IconSize, title.Height); // long names have more lines
        icon.Y = _y + (height - IconSize) / 2;
        title.Y = _y + (height - title.Height) / 2;
        if (tier != null) {
            tier.X = Padding + ContentWidth - tier.Width;
            tier.Y = _y + (height - tier.Height) / 2;
        }

        _y += height + Gap;
    }

    private void AddSection(string markup) {
        if (markup == "") {
            return;
        }

        AddNext(new ColorRect(new ColorRectConfig { Width = ContentWidth, Height = 2, Color = Color.RGB(0x151515) }));
        AddText(markup);
    }

    private void AddText(string markup) {
        if (markup == "") {
            return;
        }

        AddNext(new RichText(new TextConfig {
            Text = markup, FontSize = TextSize, Color = Color.RGB(TextColor), GlowStyle = new GlowStyle(Color.Black, 3), MaxWidth = ContentWidth
        }));
    }

    private void AddNext(DisplayObject child) {
        child.X = Padding;
        child.Y = _y;
        AddChild(child);
        _y += child.Height + Gap;
    }
}
