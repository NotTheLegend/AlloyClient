using System.Collections.Generic;
using AlloyClient.Game.Objects;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using AlloyClient.AssetLibraries.Properties;

namespace AlloyClient.Game.Components.Hud.Inventory;

public sealed class EquippedGrid : Sprite {

    public const int GridWidth = 216;

    private const byte NumSlots = 4;

    private static readonly CutEdges[] Cuts = [CutEdges.Left, CutEdges.None, CutEdges.None, CutEdges.Right];
    private readonly ItemTile[] _tileSlots = new ItemTile[4];
    private readonly CooldownOverlay _cooldown; // only for our player

    public EquippedGrid(Player owner) {
        var bg = new CutEdgeRect(new CutEdgeConfig { Width = GridWidth, Height = 56, CutX = 6, CutY = 6, Cuts = CutEdges.All, Color = Color.RGB(0x676767) });
        AddChild(bg);
        
        for (byte i = 0; i < NumSlots; i++) {
            var slot = new ItemTile(owner, i, owner == Map.LocalPlayer, Cuts[i], false, (byte)owner.Properties.SlotTypes[i], tileSize: 49, bgcolor: 0x454545);
            slot.X = i % 4 * (49 + 4) + 4;
            slot.Y = i / 4 * (49 + 4) + 3;
            AddChild(slot);
            _tileSlots[i] = slot;
        }

        if (owner != Map.LocalPlayer) {
            return;
        }

        AddChild(_cooldown = new CooldownOverlay(49));
        _cooldown.X = _tileSlots[ItemUse.AbilitySlot].X;
        _cooldown.Y = _tileSlots[ItemUse.AbilitySlot].Y;
    }
    
    public EquippedGrid(ItemDesc[] items, List<int> slotTypes) {
        var bg = new CutEdgeRect(new CutEdgeConfig { Width = GridWidth, Height = 56, CutX = 6, CutY = 6, Cuts = CutEdges.All, Color = Color.RGB(0x676767) });
        AddChild(bg);

        for (byte i = 0; i < NumSlots; i++) {
            var slot = new ItemTile(null, i, false, Cuts[i], false, (byte)slotTypes[i], tileSize: 49, bgcolor: 0x454545);
            slot.X = i % 4 * (49 + 4) + 4;
            slot.Y = i / 4 * (49 + 4) + 3;
            slot.SetItem(items[i]);
            AddChild(slot);
            _tileSlots[i] = slot;
        }
    }

    public void Update() {
        foreach (var tile in _tileSlots)
            tile.Refresh();

        if (_cooldown != null) {
            UpdateAbilitySlot();
        }
    }

    private void UpdateAbilitySlot() {
        var slot = _tileSlots[ItemUse.AbilitySlot];
        var player = Map.LocalPlayer;
        var isAbility = slot.ItemDesc is { Usable: true };

        slot.SetDim(isAbility && (player.Mp < slot.ItemDesc.MpToUse || !player.CanUseAbilities));
        _cooldown.Update(isAbility ? player.MsUntilAbility : 0, player.AbilityCooldown);
    }
}