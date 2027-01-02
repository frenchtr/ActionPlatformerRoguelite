using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Content.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using CardTextContext = TravisRFrench.ActionPlatformerRoguelite.Content.Boons.CardTextContext;
using CardTextResolver = TravisRFrench.ActionPlatformerRoguelite.Content.Boons.CardTextResolver;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons
{
    /// <summary>
    /// Builds the live card body and the hover/selection breakdown.
    /// </summary>
    public static class CardTooltipBuilder
    {
        public static BoonView ForBoon(IBoon boon, int rank, CardTextContext context)
        {
            context ??= CardTextContext.FromHost(null, rank);
            context.Rank = rank < 1 ? 1 : rank;
            context.Boon = boon;

            if (boon is IBoonTemplate template
                && BoonPresentationIndex.TryGet(template, out var presentation))
            {
                context.Effects = presentation.Effects;
                context.RankValues = template.RankValues;
                var body = ResolveBody(
                    presentation.Description,
                    presentation.Bindings,
                    presentation.RankDescriptionFormat,
                    presentation.RankBindings,
                    template.RankMode,
                    context);
                if (presentation.Bindings.Count == 0
                    && (presentation.RankBindings.Count == 0 || template.RankMode != BoonRankMode.Absolute))
                {
                    var live = ConditionalBoonCardText.Describe(boon, rank, context.Stats, context.Host);
                    if (!string.IsNullOrEmpty(live))
                    {
                        body = live;
                    }
                }

                body = AppendStatChange(body, context);
                body = AppendKeywordChange(body, context);
                var rankText = ResolveRankText(presentation.RankTextFormat, presentation.RankBindings, context);
                return new BoonView(presentation.Icon, presentation.DisplayName, body, rankText);
            }

            if (boon is Content.Boons.Relics.RelicDefinition relic)
            {
                context.Effects = relic.Effects;
                context.RankValues = relic.RankValues;
                var body = relic.Bindings.Count > 0 || relic.RankBindings.Count > 0
                    ? ResolveBody(
                        relic.Description,
                        relic.Bindings,
                        relic.RankDescriptionFormat,
                        relic.RankBindings,
                        relic.RankMode,
                        context)
                    : ConditionalBoonCardText.Describe(boon, rank, context.Stats, context.Host);
                if (relic.Bindings.Count > 0 || relic.RankBindings.Count > 0)
                {
                    body = PrefixLivePower(relic, body, context);
                    body = AppendStatChange(body, context);
                    body = AppendKeywordChange(body, context);
                }

                return new BoonView(relic.Icon, relic.DisplayName, body, string.Empty);
            }

            var fallback = ConditionalBoonCardText.Describe(boon, rank, context.Stats, context.Host);
            return new BoonView(
                boon != null ? boon.Icon : null,
                boon != null ? boon.DisplayName : string.Empty,
                fallback,
                string.Empty);
        }

        public static BoonView ForChoice(OfferingChoice choice, CardTextContext context)
        {
            if (choice == null)
            {
                return new BoonView(null, string.Empty, string.Empty, string.Empty);
            }

            if (choice.IsBoon)
            {
                return ForBoon(choice.Boon, choice.OfferRank, context);
            }

            if (choice.Asset is HealOffering heal)
            {
                context ??= CardTextContext.FromHost(null, 1);
                context.Effects = heal.Effects;
                var body = heal.Bindings.Count > 0
                    ? CardTextResolver.Resolve(heal.Description, heal.Bindings, context)
                    : heal.Description;
                return new BoonView(heal.Icon, heal.DisplayName, body, string.Empty);
            }

            return new BoonView(choice.Icon, choice.DisplayName, choice.Description, string.Empty);
        }

        public static string ForAbility(
            SignatureAbilityEntry entry,
            SignatureAbilityCatalog catalog,
            CardTextContext context)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            if (!AbilityPresentationIndex.TryGet(entry.Id, out var presentation))
            {
                return entry.Description;
            }

            context ??= CardTextContext.FromHost(null, 1);
            context.AbilityScaling = presentation.FindScaling(catalog);
            context.AuthoredRadius = presentation.AuthoredRadius;
            context.BaseCount = presentation.BaseCount;
            if (context.AbilityScaling == null)
            {
                return entry.Description;
            }

            return CardTextResolver.Resolve(presentation.Description, presentation.Bindings, context);
        }

        public static string Breakdown(IBoon boon, int rank, CardTextContext context)
        {
            var view = ForBoon(boon, rank, context);
            var builder = new StringBuilder();
            builder.Append(view.DisplayName);
            builder.Append('\n');
            builder.Append(view.Description);

            if (boon is IBoonTemplate template
                && BoonPresentationIndex.TryGet(template, out var presentation))
            {
                context.Effects = presentation.Effects;
                AppendBindingBreakdown(builder, presentation.Bindings, context);
            }
            else if (boon is Content.Boons.Relics.RelicDefinition relic)
            {
                context.Effects = relic.Effects;
                AppendBindingBreakdown(builder, relic.Bindings, context);
            }

            AppendAbilityLikeRatios(builder, context);
            return builder.ToString();
        }

        public static string AbilityBreakdown(
            SignatureAbilityEntry entry,
            SignatureAbilityCatalog catalog,
            CardTextContext context)
        {
            var builder = new StringBuilder();
            if (entry == null)
            {
                return string.Empty;
            }

            builder.Append(entry.DisplayName);
            builder.Append('\n');
            builder.Append(ForAbility(entry, catalog, context));
            if (AbilityPresentationIndex.TryGet(entry.Id, out var presentation))
            {
                context ??= CardTextContext.FromHost(null, 1);
                context.AbilityScaling = presentation.FindScaling(catalog);
                context.AuthoredRadius = presentation.AuthoredRadius;
                context.BaseCount = presentation.BaseCount;
                if (context.AbilityScaling != null)
                {
                    AppendBindingBreakdown(builder, presentation.Bindings, context);
                    AppendAbilityLikeRatios(builder, context);
                }
            }

            return builder.ToString();
        }

        private static string ResolveBody(
            string authored,
            IReadOnlyList<CardValueBinding> bindings,
            string rankFormat,
            IReadOnlyList<CardValueBinding> rankBindings,
            BoonRankMode rankMode,
            CardTextContext context)
        {
            if (rankMode == BoonRankMode.Absolute
                && !string.IsNullOrEmpty(rankFormat)
                && rankBindings != null
                && rankBindings.Count > 0)
            {
                return CardTextResolver.Resolve(rankFormat, rankBindings, context);
            }

            if (bindings != null && bindings.Count > 0)
            {
                return CardTextResolver.Resolve(authored, bindings, context);
            }

            return authored ?? string.Empty;
        }

        private static string ResolveRankText(
            string format,
            IReadOnlyList<CardValueBinding> rankBindings,
            CardTextContext context)
        {
            if (rankBindings != null && rankBindings.Count > 0)
            {
                return CardTextResolver.Resolve(format, rankBindings, context);
            }

            var shown = context.Rank < 1 ? 1 : context.Rank;
            return string.Format(string.IsNullOrEmpty(format) ? "Rank {0}" : format, shown);
        }

        private static string AppendStatChange(string body, CardTextContext context)
        {
            if (context?.Effects == null)
            {
                return body;
            }

            for (var i = 0; i < context.Effects.Count; i++)
            {
                if (!CardNumberReader.TryReadModifyStat(context.Effects[i], out var modify))
                {
                    continue;
                }

                var statId = CardTextResolver.StatIdOf(modify.StatTarget);
                if (statId == null)
                {
                    continue;
                }

                if (!TryStatPair(statId.Value, i, context, out var before, out var after))
                {
                    continue;
                }

                var line = CardTextResolver.StatLabel(statId.Value)
                    + " "
                    + before.ToString("0.##", CultureInfo.InvariantCulture)
                    + " -> "
                    + after.ToString("0.##", CultureInfo.InvariantCulture);
                return string.IsNullOrEmpty(body) ? line : body + "\n" + line;
            }

            return body;
        }

        private static string AppendKeywordChange(string body, CardTextContext context)
        {
            if (context?.Effects == null || context.Stats == null)
            {
                return body;
            }

            for (var i = 0; i < context.Effects.Count; i++)
            {
                if (context.Effects[i] is not Content.Effects.ModifyKeywordEffectTemplate modify
                    || modify.Keyword == null)
                {
                    continue;
                }

                var layer = context.Stats.GetKeyword(modify.Keyword);
                if (layer == null)
                {
                    continue;
                }

                var before = layer.Value;
                var modifier = new StatModifier(new PriorityModifierGroup(0), modify.Mode, modify.Value);
                layer.AddModifier(modifier);
                var after = layer.Value;
                layer.RemoveModifier(modifier);
                var line = modify.Keyword.name
                    + " "
                    + before.ToString("0.##", CultureInfo.InvariantCulture)
                    + " -> "
                    + after.ToString("0.##", CultureInfo.InvariantCulture);
                return string.IsNullOrEmpty(body) ? line : body + "\n" + line;
            }

            return body;
        }

        private static bool TryStatPair(
            CardStatId stat,
            int effectIndex,
            CardTextContext context,
            out float before,
            out float after)
        {
            before = 0f;
            after = 0f;
            var beforeBinding = CardValueBinding.ForStat(1, stat, CardBindingKind.StatBefore);
            var afterBinding = CardValueBinding.ForStat(2, stat, CardBindingKind.StatAfter);
            // Reuse resolver by a tiny template so preview stays in one place.
            var resolved = CardTextResolver.ResolvePlain("{1}|{2}", new[] { beforeBinding, afterBinding.WithEffectIndex(effectIndex) }, context);
            var parts = resolved.Split('|');
            if (parts.Length != 2
                || parts[0] == CardTextResolver.MissingValue
                || parts[1] == CardTextResolver.MissingValue)
            {
                return false;
            }

            return float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out before)
                && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out after);
        }

        private static string PrefixLivePower(
            Content.Boons.Relics.RelicDefinition relic,
            string body,
            CardTextContext context)
        {
            var live = ConditionalBoonCardText.Describe(relic, context.Rank, context.Stats, context.Host);
            if (string.IsNullOrEmpty(live) || live == relic.DescribeRank(context.Rank))
            {
                return body;
            }

            var authored = relic.DescribeRank(context.Rank);
            if (live.EndsWith(authored) && live.Length > authored.Length)
            {
                return live.Substring(0, live.Length - authored.Length) + body;
            }

            return body;
        }

        private static void AppendBindingBreakdown(
            StringBuilder builder,
            IReadOnlyList<CardValueBinding> bindings,
            CardTextContext context)
        {
            if (bindings == null)
            {
                return;
            }

            for (var i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (binding == null)
                {
                    continue;
                }

                builder.Append('\n');
                builder.Append('{');
                builder.Append(binding.Index);
                builder.Append("} ");
                builder.Append(binding.Kind);
                builder.Append(' ');
                builder.Append(CardTextResolver.Resolve("{" + binding.Index + "}", new[] { binding }, context));
            }
        }

        private static void AppendAbilityLikeRatios(StringBuilder builder, CardTextContext context)
        {
            var scaling = context?.AbilityScaling;
            if (scaling == null)
            {
                return;
            }

            builder.Append('\n');
            builder.Append("Attack Power x");
            builder.Append(scaling.AttackPowerRatio.ToString("0.##", CultureInfo.InvariantCulture));
            builder.Append(", Ability Power x");
            builder.Append(scaling.AbilityPowerRatio.ToString("0.##", CultureInfo.InvariantCulture));
        }
    }
}
