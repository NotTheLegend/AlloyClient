using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.Game.Objects;
using AlloyClient.Utils;

namespace AlloyClient.Game.Components.Hud.Inventory;

public sealed class PotionSlots : Sprite {

    private const int Gap = 5;

    private readonly Player _owner;
    private readonly PotionSlot _health = new(Const.HealthPotion, true);
    private readonly PotionSlot _magic = new(Const.MagicPotion, false);

    public PotionSlots(Player owner) {
        _owner = owner;

        AddChild(_health);
        _magic.X = PotionSlot.SlotWidth + Gap;
        AddChild(_magic);

        _owner.PotionUpdate.Add(Refresh);
        Refresh();
    }

    private void Refresh() {
        _health.SetCount(_owner.HealthStackCount);
        _magic.SetCount(_owner.MagicStackCount);
    }

    private class PotionSlot : Sprite {

        public const int SlotWidth = 101;
        private const int SlotHeight = 26;
        private const int Cut = 4;
        private const int IconSize = 28;

        private readonly SimpleText _countText;

        public PotionSlot(ushort potionType, bool isLeft) {
            DrawBackground(isLeft ? Cut : 0, isLeft ? 0 : Cut);

            AddChild(new ObjectRect(new ObjectRectConfig {
                Texture = TextureHelper.FromGameAtlas(potionType), X = 35, Y = SlotHeight / 2, Width = IconSize, Height = IconSize, Anchor = UiAnchor.Middle
            }));

            _countText = AddChild(new SimpleText(new TextConfig {
                X = 65, Y = SlotHeight / 2, FontSize = 16, FontType = FontType.Bold, GlowStyle = new GlowStyle(Color.Black, 3), Anchor = UiAnchor.Middle
            }));
        }

        public void SetCount(int count) {
            var fill = Math.Clamp((float)count / Const.MaxPotions, 0f, 1f);
            _countText.SetText($"{count}/{Const.MaxPotions}");
            _countText.SetColor(new Color(Math.Min(2f - fill * 2f, 1f), Math.Min(fill * 2f, 1f), 0f)); // red > yellow > green
        }

        private void DrawBackground(int leftCut, int rightCut) {
            var g = Graphics;
            g.SetOutline(3, 0x3E3D3D);
            g.BeginFill(0x242222);
            g.MoveTo(leftCut, 0);
            g.LineTo(SlotWidth - rightCut, 0);
            g.LineTo(SlotWidth, rightCut);
            g.LineTo(SlotWidth, SlotHeight - rightCut);
            g.LineTo(SlotWidth - rightCut, SlotHeight);
            g.LineTo(leftCut, SlotHeight);
            g.LineTo(0, SlotHeight - leftCut);
            g.LineTo(0, leftCut);
            g.EndFill();
        }
    }
}
