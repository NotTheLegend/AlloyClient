using System.Linq;
using AlloyClient.Assets.XmlStructs;
using AlloyClient.Game.Objects.Util;

namespace AlloyClient.Ui.Components.Tooltips;

/// <summary> Describes what one of the item's effects does when it's used </summary>
public sealed class ActivateEffectText {

    // What the server uses when the XML doesn't say it
    private const float DefaultStasisRadius = 3;
    private const int DefaultLightningTargets = 3;
    private const int DefaultNovaShots = 20;
    private const string DefaultTrapEffect = "Slowed";
    private const string DefaultStance = "Ninja Speedy";

    private readonly ItemComparison _comparison;
    private readonly ActivateEffectDesc _effect;
    private readonly ActivateEffectDesc _equipped;

    private ActivateEffectText(ItemComparison comparison, ActivateEffectDesc effect) {
        _comparison = comparison;
        _effect = effect;
        _equipped = FindEquipped();
    }

    /// <summary> Returns null when there's nothing to show </summary>
    public static string Create(ItemComparison comparison, ActivateEffectDesc effect) => effect.IgnoreOnTooltip ? null : new ActivateEffectText(comparison, effect).Describe();

    private string Describe() => _effect.Effect switch {
        "IncrementStat" => StatsUtil.FromId(_effect.Stats) is { } stat ? $"Increases {Neutral(stat)} by {Neutral(TooltipMarkup.Format(_effect.Amount))}" : null,
        "Heal" => $"Heals {Amount()} HP",
        "Magic" => $"Heals {Amount()} MP",
        "HealNova" => $"Heals {Amount()} HP in {Range()} sqrs",
        "MagicNova" => $"Heals {Amount()} MP in {Range()} sqrs",
        "StatBoostSelf" => StatBoost() is { } boost ? $"On Self: {boost} for {Duration()} secs" : null,
        "StatBoostAura" => StatBoost() is { } boost ? $"On Allies: {boost} in {Range()} sqrs for {Duration()} secs" : null,
        "ConditionEffectSelf" => $"On Self: {Condition()} for {Duration()} secs",
        "ConditionEffectAura" => $"On Allies: {Condition()} in {Range()} sqrs for {Duration()} secs",
        "GenericActivate" => DescribeGeneric(),
        "ClearConditionEffectSelf" => $"On Self: Removes {ClearedCondition()}",
        "ClearConditionEffectAura" => $"On Allies: Removes {ClearedCondition()} in {Range()} sqrs",
        "RemoveNegativeConditionsSelf" => "On Self: Removes all negative effects",
        "RemoveNegativeConditions" => $"On Allies: Removes all negative effects in {Range()} sqrs",
        "BulletNova" => $"{Special("Spell:")} {Value(effect => effect.NumShots, item => GetNovaShots(item))} shots",
        "BulletCreate" => $"Fires {Value(effect => Math.Max(1, effect.NumShots))} shots at the cursor",
        "SheatheAttack" when _comparison.Item.MultiPhase => $"Hold for {Neutral(_effect.ConditionName ?? DefaultStance)}, release to attack",
        "Teleport" => "Teleports to the cursor",
        "Decoy" => $"Decoy: Lasts for {Duration()} secs",
        "PoisonGrenade" => DescribePoison(),
        "VampireBlast" => $"Skull: Deals {TotalDamage()} damage in {Radius()} sqrs and heals allies for the damage dealt",
        "Trap" => DescribeTrap(),
        "StasisBlast" => $"Puts enemies in {Radius(DefaultStasisRadius)} sqrs in Stasis for {Duration()} secs",
        "Lightning" => $"Lightning: Hits {Value(effect => GetLightningTargets(effect))} enemies for {TotalDamage()} damage{InflictedCondition(_effect.ConditionName)}",
        _ => null
    };

    private string DescribeGeneric() {
        if (_effect.ConditionName == null) {
            return null;
        }

        var target = _effect.Target == "enemy" ? "Enemies" : "Allies";
        var center = _effect.Center == "mouse" ? " at the cursor" : "";
        return $"On {target}: {Condition()} in {Range()} sqrs{center} for {Duration()} secs";
    }

    private string DescribePoison() {
        var impact = _effect.ImpactDamage > 0 ? $" ({Scaled(effect => effect.ImpactDamage, 0)} on impact)" : "";
        return $"Poison: Deals {TotalDamage()} damage{impact} in {Radius()} sqrs for {Value(effect => effect.DurationSec)} secs{InflictedCondition(_effect.ConditionName)}";
    }

    private string DescribeTrap() => $"Trap: Deals {TotalDamage()} damage in {Radius()} sqrs{InflictedCondition(_effect.ConditionName ?? DefaultTrapEffect)}";

    #region Parts of a description

    private string Amount() => Scaled(effect => effect.Amount, 0);

    private string TotalDamage() => Scaled(effect => effect.TotalDamage, 0);

    private string Range() => Scaled(effect => effect.Range);

    private string Duration() => Scaled(effect => effect.DurationSec);

    private string Radius(float defaultRadius = 0) => Value(effect => effect.Radius > 0 ? effect.Radius : defaultRadius);

    private string Condition() => TooltipMarkup.Colored(_effect.ConditionName ?? "Nothing", GetNameColor(effect => effect.ConditionName == _effect.ConditionName));

    private string ClearedCondition() {
        var condition = Neutral(_effect.ConditionName ?? "Nothing");
        return _effect.ExistingConditionName == null ? condition : $"{condition} if {Neutral(_effect.ExistingConditionName)}";
    }

    private string InflictedCondition(string condition) {
        if (condition == null || _effect.EffectDuration <= 0) {
            return "";
        }

        var name = TooltipMarkup.Colored(condition, GetNameColor(effect => effect.ConditionName == _effect.ConditionName));
        return $"\nInflicts {name} for {Value(effect => effect.EffectDuration)} secs";
    }

    private string StatBoost() {
        var stat = StatsUtil.FromId(_effect.Stats);
        if (stat == null) {
            return null;
        }

        var sign = _effect.Amount > 0 ? "+" : "";
        return $"{sign}{Amount()} {TooltipMarkup.Colored(stat, GetNameColor(effect => effect.Stats == _effect.Stats))}";
    }

    private static string Neutral(string text) => TooltipMarkup.Colored(text, TooltipMarkup.NeutralColor);

    private static string Special(string text) => TooltipMarkup.Colored(text, TooltipMarkup.SpecialColor);

    #endregion

    #region Values

    private string Value(Func<ActivateEffectDesc, float> getValue) => _comparison.Number(getValue(_effect), _equipped == null ? null : getValue(_equipped));

    // For the ones that can also come from the item itself
    private string Value(Func<ActivateEffectDesc, float> getValue, Func<ItemDesc, float> getDefault) {
        var value = getValue(_effect);
        float? equipped = _equipped == null ? null : getValue(_equipped);
        return _comparison.Number(value > 0 ? value : getDefault(_comparison.Item), equipped is null or > 0 ? equipped : getDefault(_comparison.Equipped));
    }

    /// <summary> Also shows how much comes from the player's wisdom, for the values that get better with it </summary>
    private string Scaled(Func<ActivateEffectDesc, float> getValue, int decimals = 1) {
        var value = ScaleValue(_effect, getValue, decimals);
        float? equipped = _equipped == null ? null : ScaleValue(_equipped, getValue, decimals);
        var text = _comparison.Number(value, equipped);
        var bonus = value - getValue(_effect);
        return bonus > 0 ? $"{text} {TooltipMarkup.Colored($"(+{TooltipMarkup.Format(bonus)})", TooltipMarkup.WisModColor)}" : text;
    }

    private float ScaleValue(ActivateEffectDesc effect, Func<ActivateEffectDesc, float> getValue, int decimals) {
        var value = getValue(effect);
        return effect.UseWisMod ? _comparison.ApplyWisMod(value, decimals) : value;
    }

    private static float GetNovaShots(ItemDesc item) => item.SpellProjectiles > 0 ? item.SpellProjectiles : DefaultNovaShots;

    private static float GetLightningTargets(ActivateEffectDesc effect) => effect.MaxTargets > 0 ? effect.MaxTargets : DefaultLightningTargets;

    #endregion

    // Stats and conditions are only new when none of the equipped item's effects give them
    private uint GetNameColor(Func<ActivateEffectDesc, bool> isSame) {
        var hasSame = _comparison.Equipped?.ActivateEffects.Any(effect => effect.Effect == _effect.Effect && isSame(effect)) ?? false;
        return hasSame ? TooltipMarkup.NeutralColor : _comparison.NewColor;
    }

    // Items can have the same effect more than once, so the one that gives the same thing goes first
    private ActivateEffectDesc FindEquipped() {
        if (_comparison.Equipped == null) {
            return null;
        }

        if (_comparison.Equipped == _comparison.Item) {
            return _effect;
        }

        var candidates = _comparison.Equipped.ActivateEffects.Where(IsSameEffect).ToArray();
        var index = Array.IndexOf(_comparison.Item.ActivateEffects.Where(IsSameEffect).ToArray(), _effect);
        return candidates.FirstOrDefault(effect => effect.Stats == _effect.Stats && effect.ConditionName == _effect.ConditionName) ?? candidates.ElementAtOrDefault(index);
    }

    private bool IsSameEffect(ActivateEffectDesc other) => other.Effect == _effect.Effect;
}
