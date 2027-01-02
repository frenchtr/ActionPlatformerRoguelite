using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Fills indexed placeholders from live bindings and emits TextMeshPro rich text.
    /// </summary>
    public static class CardTextResolver
    {
        public const string MissingValue = "?";

        private static readonly Regex Placeholder = new(@"\{(\d+)\}", RegexOptions.Compiled);

        public static string Resolve(
            string template,
            IReadOnlyList<CardValueBinding> bindings,
            CardTextContext context)
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            var warned = false;
            return Placeholder.Replace(template, match =>
            {
                if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
                    || !TryFind(bindings, index, out var binding)
                    || !TryRead(binding, context, out var value))
                {
                    WarnOnce(ref warned, template, match.Value);
                    return MissingValue;
                }

                return Format(binding, value);
            });
        }

        public static string ResolvePlain(
            string template,
            IReadOnlyList<CardValueBinding> bindings,
            CardTextContext context)
        {
            return StripRichText(Resolve(template, bindings, context));
        }

        public static string StripRichText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var stripped = Regex.Replace(text, "<.*?>", string.Empty);
            return stripped;
        }

        public static bool TryValidate(
            string template,
            IReadOnlyList<CardValueBinding> bindings,
            int effectCount,
            out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(template))
            {
                return true;
            }

            var seen = new HashSet<int>();
            foreach (Match match in Placeholder.Matches(template))
            {
                var index = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                seen.Add(index);
                if (!TryFind(bindings, index, out var binding))
                {
                    error = "Missing binding for placeholder {" + index + "}.";
                    return false;
                }

                if (binding.Kind == CardBindingKind.Effect
                    && (binding.EffectIndex < 0 || binding.EffectIndex >= effectCount))
                {
                    error = "Placeholder {" + index + "} points at effect index " + binding.EffectIndex + ".";
                    return false;
                }
            }

            if (bindings == null)
            {
                return true;
            }

            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding == null)
                {
                    continue;
                }

                if (!seen.Contains(binding.Index) && Placeholder.IsMatch(template))
                {
                    // Extra bindings are allowed when a tooltip uses them.
                }
            }

            return true;
        }

        private static bool TryFind(IReadOnlyList<CardValueBinding> bindings, int index, out CardValueBinding binding)
        {
            binding = null;
            if (bindings == null)
            {
                return false;
            }

            for (var i = 0; i < bindings.Count; i++)
            {
                if (bindings[i] != null && bindings[i].Index == index)
                {
                    binding = bindings[i];
                    return true;
                }
            }

            return false;
        }

        private static bool TryRead(CardValueBinding binding, CardTextContext context, out float value)
        {
            value = 0f;
            context ??= new CardTextContext();
            switch (binding.Kind)
            {
                case CardBindingKind.Effect:
                    return TryReadEffect(binding, context, out value);
                case CardBindingKind.AbilityOutput:
                    return TryReadAbility(binding, context, out value);
                case CardBindingKind.Stat:
                    return TryReadStat(binding.Stat, context, out value);
                case CardBindingKind.RankValue:
                    return TryReadRankValue(context, out value);
                case CardBindingKind.StatBefore:
                    return TryReadStat(binding.Stat, context, out value);
                case CardBindingKind.StatAfter:
                    return TryPreviewStat(binding, context, out value);
                case CardBindingKind.LiveManaStrikeCost:
                    value = ConditionalBoonCardText.ResolveManaStrikeCost(context.Host);
                    return true;
                case CardBindingKind.Rank:
                    value = context.Rank < 1 ? 1 : context.Rank;
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryReadEffect(CardValueBinding binding, CardTextContext context, out float value)
        {
            value = 0f;
            var effects = context.Effects;
            if (effects == null || binding.EffectIndex < 0 || binding.EffectIndex >= effects.Count)
            {
                return false;
            }

            if (!CardNumberReader.TryRead(effects[binding.EffectIndex], binding.Slot, out value))
            {
                return false;
            }

            if (binding.Absolute)
            {
                value = Mathf.Abs(value);
            }

            return true;
        }

        private static bool TryReadAbility(CardValueBinding binding, CardTextContext context, out float value)
        {
            value = 0f;
            var scaling = context.AbilityScaling;
            if (scaling == null)
            {
                return false;
            }

            switch (binding.AbilityOutput)
            {
                case CardAbilityOutput.AttackPowerRatio:
                    value = scaling.AttackPowerRatio;
                    return true;
                case CardAbilityOutput.AbilityPowerRatio:
                    value = scaling.AbilityPowerRatio;
                    return true;
                case CardAbilityOutput.Count:
                    if (context.AbilityOwner != null)
                    {
                        value = scaling.ResolveCount(context.AbilityOwner, context.BaseCount);
                        return true;
                    }

                    if (context.Stats?.AbilityPower != null)
                    {
                        value = AbilityScalingMath.ResolveCount(
                            context.BaseCount,
                            context.Stats.AbilityPower.Value,
                            scaling.AbilityPowerCountRatio,
                            scaling.CountFlat);
                        return true;
                    }

                    return false;
                case CardAbilityOutput.Radius:
                    if (context.AbilityOwner != null)
                    {
                        value = scaling.ResolveRadius(context.AbilityOwner, context.AuthoredRadius);
                        return true;
                    }

                    if (context.Stats?.AbilityRadius != null && context.Stats.AbilityPower != null)
                    {
                        value = AbilityScalingMath.ResolveRadius(
                            context.AuthoredRadius,
                            context.Stats.AbilityRadius.Value,
                            context.Stats.AbilityRadius.Base,
                            scaling.AbilityRadiusRatio,
                            context.Stats.AbilityPower.Value,
                            scaling.AbilityPowerRadiusRatio);
                        return true;
                    }

                    value = Mathf.Max(0f, context.AuthoredRadius);
                    return true;
                default:
                    if (context.AbilityOwner != null && scaling.TryResolveDamage(context.AbilityOwner, out value))
                    {
                        return true;
                    }

                    if (context.Stats?.AttackPower != null && context.Stats.AbilityPower != null)
                    {
                        value = AbilityScalingMath.ResolveDamage(
                            context.Stats.AttackPower.Value,
                            context.Stats.AbilityPower.Value,
                            scaling.AttackPowerRatio,
                            scaling.AbilityPowerRatio,
                            scaling.Flat);
                        return true;
                    }

                    return false;
            }
        }

        private static bool TryReadStat(CardStatId statId, CardTextContext context, out float value)
        {
            value = 0f;
            var stat = ResolveStat(statId, context);
            if (stat == null)
            {
                return false;
            }

            value = stat.Value;
            return true;
        }

        private static bool TryPreviewStat(CardValueBinding binding, CardTextContext context, out float value)
        {
            value = 0f;
            var stat = ResolveStat(binding.Stat, context);
            if (stat == null)
            {
                return false;
            }

            if (!TryFindModifyStat(binding, context, out var modify))
            {
                value = stat.Value;
                return true;
            }

            var modifier = new StatModifier(
                new PriorityModifierGroup(0),
                modify.Mode,
                modify.Value);
            stat.AddModifier(modifier);
            value = stat.Value;
            stat.RemoveModifier(modifier);
            return true;
        }

        private static bool TryFindModifyStat(
            CardValueBinding binding,
            CardTextContext context,
            out ModifyStatEffectTemplate modify)
        {
            modify = null;
            var effects = context.Effects;
            if (effects == null)
            {
                return false;
            }

            if (binding.EffectIndex >= 0 && binding.EffectIndex < effects.Count
                && CardNumberReader.TryReadModifyStat(effects[binding.EffectIndex], out modify)
                && StatMatches(modify.StatTarget, binding.Stat))
            {
                return true;
            }

            for (var i = 0; i < effects.Count; i++)
            {
                if (CardNumberReader.TryReadModifyStat(effects[i], out modify)
                    && StatMatches(modify.StatTarget, binding.Stat))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool StatMatches(EffectStatTarget target, CardStatId stat)
        {
            switch (target)
            {
                case EffectStatTarget.AttackPower:
                    return stat == CardStatId.AttackPower;
                case EffectStatTarget.AbilityPower:
                    return stat == CardStatId.AbilityPower;
                case EffectStatTarget.AbilityRadius:
                    return stat == CardStatId.AbilityRadius;
                case EffectStatTarget.MaximumHealth:
                    return stat == CardStatId.MaximumHealth;
                case EffectStatTarget.MaximumMana:
                    return stat == CardStatId.MaximumMana;
                case EffectStatTarget.MoveSpeed:
                    return stat == CardStatId.MoveSpeed;
                case EffectStatTarget.XpGainMultiplier:
                    return stat == CardStatId.XpGain;
                case EffectStatTarget.GoldGainMultiplier:
                    return stat == CardStatId.GoldGain;
                case EffectStatTarget.ShopPriceMultiplier:
                    return stat == CardStatId.ShopPrice;
                default:
                    return false;
            }
        }

        public static CardStatId? StatIdOf(EffectStatTarget target)
        {
            switch (target)
            {
                case EffectStatTarget.AttackPower:
                    return CardStatId.AttackPower;
                case EffectStatTarget.AbilityPower:
                    return CardStatId.AbilityPower;
                case EffectStatTarget.AbilityRadius:
                    return CardStatId.AbilityRadius;
                case EffectStatTarget.MaximumHealth:
                    return CardStatId.MaximumHealth;
                case EffectStatTarget.MaximumMana:
                    return CardStatId.MaximumMana;
                case EffectStatTarget.MoveSpeed:
                    return CardStatId.MoveSpeed;
                case EffectStatTarget.XpGainMultiplier:
                    return CardStatId.XpGain;
                case EffectStatTarget.GoldGainMultiplier:
                    return CardStatId.GoldGain;
                case EffectStatTarget.ShopPriceMultiplier:
                    return CardStatId.ShopPrice;
                default:
                    return null;
            }
        }

        public static string StatLabel(CardStatId stat)
        {
            switch (stat)
            {
                case CardStatId.Might:
                    return "Might";
                case CardStatId.AttackPower:
                    return "Attack Power";
                case CardStatId.AbilityPower:
                    return "Ability Power";
                case CardStatId.AbilityRadius:
                    return "Ability Radius";
                case CardStatId.MaximumHealth:
                    return "Maximum Health";
                case CardStatId.MaximumMana:
                    return "Maximum Mana";
                case CardStatId.MoveSpeed:
                    return "Move Speed";
                case CardStatId.Bleed:
                    return "Bleed";
                case CardStatId.XpGain:
                    return "Experience";
                case CardStatId.GoldGain:
                    return "Gold";
                case CardStatId.ShopPrice:
                    return "Shop Price";
                default:
                    return stat.ToString();
            }
        }

        private static IStat ResolveStat(CardStatId statId, CardTextContext context)
        {
            var stats = context.Stats;
            if (stats == null && context.Host != null)
            {
                context.Host.TryGet(out stats);
            }

            switch (statId)
            {
                case CardStatId.Might:
                    return stats?.Might;
                case CardStatId.AttackPower:
                    return stats?.AttackPower;
                case CardStatId.AbilityPower:
                    return stats?.AbilityPower;
                case CardStatId.AbilityRadius:
                    return stats?.AbilityRadius;
                case CardStatId.Bleed:
                    var keyword = Keywords.Bleed;
                    return keyword != null && stats != null ? stats.GetKeyword(keyword) : null;
                case CardStatId.MaximumHealth:
                    return TryHost<IHasHealth>(context, out var health) ? health.Health?.Maximum : null;
                case CardStatId.MaximumMana:
                    return TryHost<IMana>(context, out var mana) ? mana.Maximum : null;
                case CardStatId.MoveSpeed:
                    return TryHost<IHasMoveSpeed>(context, out var move) ? move.MoveSpeed : null;
                case CardStatId.XpGain:
                    return TryHost<Domain.Runs.RunEconomy.IRunRewardScalars>(context, out var xp) ? xp.XpGain : null;
                case CardStatId.GoldGain:
                    return TryHost<Domain.Runs.RunEconomy.IRunRewardScalars>(context, out var gold) ? gold.GoldGain : null;
                case CardStatId.ShopPrice:
                    return TryHost<Domain.Runs.RunEconomy.IRunRewardScalars>(context, out var shop) ? shop.ShopPrice : null;
                default:
                    return null;
            }
        }

        private static bool TryHost<T>(CardTextContext context, out T capability) where T : class
        {
            capability = null;
            return context.Host != null && context.Host.TryGet(out capability);
        }

        private static bool TryReadRankValue(CardTextContext context, out float value)
        {
            value = 0f;
            var values = context.RankValues;
            var rank = context.Rank < 1 ? 1 : context.Rank;
            if (values == null || rank < 1 || rank > values.Count)
            {
                return false;
            }

            value = values[rank - 1];
            return true;
        }

        private static string Format(CardValueBinding binding, float value)
        {
            var format = binding.Format;
            string number;
            if (string.Equals(format, "percent", StringComparison.OrdinalIgnoreCase))
            {
                number = (value * 100f).ToString("0.##", CultureInfo.InvariantCulture);
            }
            else if (string.Equals(format, "integer", StringComparison.OrdinalIgnoreCase))
            {
                number = Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                number = value.ToString(format, CultureInfo.InvariantCulture);
            }

            var builder = new StringBuilder();
            if (!string.IsNullOrEmpty(binding.Icon))
            {
                var icons = binding.Icon.Split(',');
                for (var i = 0; i < icons.Length; i++)
                {
                    var icon = icons[i].Trim();
                    if (icon.Length == 0)
                    {
                        continue;
                    }

                    builder.Append("<sprite name=\"");
                    builder.Append(icon);
                    builder.Append("\">");
                }
            }

            if (!string.IsNullOrEmpty(binding.Color))
            {
                builder.Append("<color=");
                builder.Append(binding.Color);
                builder.Append('>');
                builder.Append(number);
                builder.Append("</color>");
            }
            else
            {
                builder.Append(number);
            }

            return builder.ToString();
        }

        private static void WarnOnce(ref bool warned, string template, string placeholder)
        {
            if (warned)
            {
                return;
            }

            warned = true;
            Debug.LogWarning("Card text placeholder " + placeholder + " could not be resolved in: " + template);
        }
    }
}
