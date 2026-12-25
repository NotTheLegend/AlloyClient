using System.Collections.Generic;
using System.Linq;
using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Objects.Util;
using Alloy.UiLib.BuiltIn;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> The part of an item's tooltip with everything that it does, compared with what the player has equipped </summary>
public sealed class ItemStatsText {

    // These say how many shots there are on their own
    private static readonly string[] ShootingEffects = ["BulletNova", "BulletCreate"];

    private readonly List<string> _lines = [];
    private readonly ItemComparison _comparison;
    private readonly ItemDesc _item;
    private readonly ItemDesc _equipped;

    private ItemStatsText(ItemComparison comparison) {
        _comparison = comparison;
        _item = comparison.Item;
        _equipped = comparison.Equipped;
    }

    public static string Create(ItemComparison comparison) {
        var text = new ItemStatsText(comparison);
        text.AddExtraInfo();
        text.AddProjectile();
        text.AddActivateEffects();
        text.AddStatBoosts();
        text.AddGeneral();
        return string.Join('\n', text._lines);
    }

    private void AddExtraInfo() {
        var color = _equipped == null ? _comparison.NewColor : TooltipMarkup.NeutralColor;
        foreach (var info in _item.ExtraInfo) {
            var separator = info.Name == "" ? "" : info.Name.EndsWith(':') ? " " : ": ";
            _lines.Add($"{RichText.Escape(info.Name)}{separator}{TooltipMarkup.Colored(info.Description, color)}");
        }
    }

    private void AddProjectile() {
        var projectile = _item.Projectiles;
        if (projectile == null) {
            return;
        }

        var equipped = _equipped?.Projectiles;
        if (!_item.ActivateEffects.Any(effect => ShootingEffects.Contains(effect.Effect))) {
            AddNumber("Shots", _item.NumProjectiles, equipped == null ? null : _equipped.NumProjectiles);
        }

        AddProjectileEffects(projectile, equipped);

        var damage = projectile.MinDamage == projectile.MaxDamage ? $"{projectile.MinDamage}" : $"{projectile.MinDamage} - {projectile.MaxDamage}";
        _lines.Add($"Damage: {TooltipMarkup.Colored(damage, _comparison.GetColor(GetAverageDamage(projectile), equipped == null ? null : GetAverageDamage(equipped)))}");
        AddNumber("Range", GetRange(projectile), equipped == null ? null : GetRange(equipped));

        if (ItemConstants.IsWeapon(_item.SlotType)) {
            AddNumber("Rate of Fire", MathF.Round(_item.RateOfFire * 100), _equipped == null ? null : MathF.Round(_equipped.RateOfFire * 100), suffix: "%");
        }

        if (_item.NumProjectiles > 1 && _item.ArcGap > 0) {
            AddNumber("Arc Gap", _item.ArcGap, _equipped is { NumProjectiles: > 1, ArcGap: > 0 } ? _equipped.ArcGap : null, true);
        }

        AddFlag(projectile.ArmorPiercing, "Shots ignore defense of target", TooltipMarkup.SpecialColor);
        AddFlag(projectile.Boomerang, "Shots boomerang");
        AddFlag(projectile.MultiHit, "Shots hit multiple targets");
        AddFlag(projectile.PassesCover, "Shots pass through obstacles");
        AddFlag(projectile.Parametric, "Shots are parametric");
    }

    private void AddProjectileEffects(ProjectileDesc projectile, ProjectileDesc equipped) {
        if (projectile.Effects.Length == 0) {
            return;
        }

        _lines.Add("Shot Effect(s):");
        foreach (var effect in projectile.Effects) {
            var other = equipped?.Effects.FirstOrDefault(e => e.EffectName == effect.EffectName);
            var color = _comparison.GetColor(effect.DurationMS, other?.DurationMS);
            _lines.Add($"Inflicts {TooltipMarkup.Colored(effect.EffectName, color)} for {TooltipMarkup.Colored(TooltipMarkup.Format(effect.DurationMS / 1000f), color)} secs");
        }
    }

    private void AddActivateEffects() {
        var lines = _item.ActivateEffects.Select(effect => ActivateEffectText.Create(_comparison, effect)).Where(line => line != null).ToArray();
        if (lines.Length == 0) {
            return;
        }

        _lines.Add("On Use:");
        _lines.AddRange(lines);
    }

    private void AddStatBoosts() {
        var boosts = _item.ActivateOnEquips.Where(boost => StatsUtil.FromId(boost.Stat) != null).ToArray();
        if (boosts.Length == 0) {
            return;
        }

        _lines.Add("On Equip:");
        foreach (var boost in boosts) {
            // Not having the stat is the same as a boost of 0
            var equipped = _equipped?.ActivateOnEquips.FirstOrDefault(b => b.Stat == boost.Stat)?.Amount ?? 0;
            var color = _comparison.GetColor(boost.Amount, equipped);
            _lines.Add(TooltipMarkup.Colored($"{TooltipMarkup.FormatSigned(boost.Amount)} {StatsUtil.FromId(boost.Stat)}", color));
        }
    }

    private void AddGeneral() {
        if (_item.Doses > 0) {
            AddNumber("Doses", _item.Doses, null, suffix: _item.MaxDoses > 0 ? $" / {_item.MaxDoses}" : "");
        }

        if (_item.Usable) {
            var cost = GetMpCost(_item);
            if (cost > 0) {
                AddNumber("MP Cost", cost, _equipped == null ? null : GetMpCost(_equipped), true);
            }

            AddNumber("Cooldown", _item.Cooldown, _equipped?.Cooldown, true, " secs");
        }

        if (_item.Resurrects) {
            _lines.Add("This item resurrects you from death");
        }

        if (_item.FameBonus > 0) {
            AddNumber("Fame Bonus", _item.FameBonus, _equipped?.FameBonus, suffix: "%");
        }
    }

    private void AddNumber(string label, float value, float? equipped, bool lowerIsBetter = false, string suffix = "")
        => _lines.Add($"{label}: {_comparison.Number(value, equipped, lowerIsBetter, suffix)}");

    private void AddFlag(bool isSet, string text, uint color = TooltipMarkup.NeutralColor) {
        if (isSet) {
            _lines.Add(TooltipMarkup.Colored(text, color));
        }
    }

    private static float GetAverageDamage(ProjectileDesc projectile) => (projectile.MinDamage + projectile.MaxDamage) / 2f;

    private static float GetRange(ProjectileDesc projectile) => MathF.Round(projectile.Speed * projectile.LifetimeMS / 10000f, 2);

    // Stars pay when the key is released
    private static int GetMpCost(ItemDesc item) => item.MultiPhase ? item.MpEndCost : item.MpCost;
}
