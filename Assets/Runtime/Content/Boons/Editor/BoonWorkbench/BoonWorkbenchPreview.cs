using System.Collections.Generic;
using System.Text.RegularExpressions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// One binding row in the preview panel: where the placeholder reads from and its value at the previewed rank.
    /// </summary>
    public sealed class BoonPreviewBinding
    {
        public string Scope;
        public int Index;
        public CardBindingKind Kind;
        public string Source;
        public string Value;
        public bool Used;
        public bool NeedsLiveContext;
    }

    /// <summary>
    /// What the card shows at one rank, resolved offline with the real card text resolver.
    /// </summary>
    public sealed class BoonPreview
    {
        public string DisplayName = string.Empty;
        public string Description = string.Empty;
        public string Flavor = string.Empty;
        public string RankText = string.Empty;
        public string RankLabel = string.Empty;
        public Color RarityColor = Color.white;
        public Sprite Icon;
        public int Rank;
        public int RankCap;
        public int PreviewMaxRank = 1;
        public bool Uncapped;
        public List<BoonPreviewBinding> Bindings = new List<BoonPreviewBinding>();
        public List<string> UnboundPlaceholders = new List<string>();
    }

    public static class BoonWorkbenchPreview
    {
        public const int DefaultUncappedPreviewRanks = 5;
        public const string LivePlaceholder = "(live)";

        private static readonly Regex Placeholder = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        public static BoonPreview For(IBoon boon, int rank, BoonPresentation presentation)
        {
            var result = new BoonPreview();
            if (boon == null)
            {
                return result;
            }

            result.RankCap = boon.RankCap;
            result.Uncapped = result.RankCap <= 0;
            result.PreviewMaxRank = result.Uncapped ? DefaultUncappedPreviewRanks : result.RankCap;
            result.Rank = Mathf.Clamp(rank < 1 ? 1 : rank, 1, Mathf.Max(1, result.PreviewMaxRank));
            result.RarityColor = BoonRarityColors.For(boon.Rarity);
            result.Icon = boon.Icon;
            result.DisplayName = boon.DisplayName ?? string.Empty;

            var context = new CardTextContext
            {
                Rank = result.Rank,
                Effects = EffectsOf(boon),
                RankValues = boon.RankValues,
                Boon = boon,
            };

            if (boon is IBoonTemplate template)
            {
                FillTemplate(result, template, presentation, context);
            }
            else if (boon is RelicDefinition relic)
            {
                FillRelic(result, relic, context);
            }
            else
            {
                result.Description = boon.Description ?? string.Empty;
                result.Flavor = (boon as Content.Boons.Evolutions.EvolutionDefinition) != null
                    ? ((Content.Boons.Evolutions.EvolutionDefinition)boon).FlavorText
                    : string.Empty;
            }

            result.RankLabel = BoonRarityColors.Label(boon.Rarity, result.Rank, result.RankCap);
            return result;
        }

        private static IReadOnlyList<EffectTemplate> EffectsOf(IBoon boon)
        {
            if (boon is IBoonTemplate template)
            {
                return ((BoonTemplate)template).Effects;
            }

            if (boon is RelicDefinition relic)
            {
                return relic.Effects;
            }

            if (boon is Content.Boons.Evolutions.EvolutionDefinition evolution)
            {
                return evolution.Effects;
            }

            return null;
        }

        public static bool IsLiveKind(CardBindingKind kind)
        {
            switch (kind)
            {
                case CardBindingKind.Stat:
                case CardBindingKind.StatBefore:
                case CardBindingKind.StatAfter:
                case CardBindingKind.AbilityOutput:
                case CardBindingKind.LiveManaStrikeCost:
                    return true;
                default:
                    return false;
            }
        }

        private static void FillTemplate(
            BoonPreview result,
            IBoonTemplate template,
            BoonPresentation presentation,
            CardTextContext context)
        {
            if (presentation == null)
            {
                var authored = template as IBoon;
                result.Description = authored != null ? authored.Description ?? string.Empty : string.Empty;
                return;
            }

            result.DisplayName = presentation.DisplayName;
            result.Icon = presentation.Icon;
            result.Flavor = presentation.FlavorText;

            var useRankFormat = template.RankMode == BoonRankMode.Absolute
                && !string.IsNullOrEmpty(presentation.RankDescriptionFormat)
                && presentation.RankBindings.Count > 0;
            if (useRankFormat)
            {
                result.Description = Resolve(
                    presentation.RankDescriptionFormat,
                    presentation.RankBindings,
                    context,
                    result);
            }
            else if (presentation.Bindings.Count > 0)
            {
                result.Description = Resolve(presentation.Description, presentation.Bindings, context, result);
            }
            else
            {
                var live = ConditionalBoonCardText.Describe(template as IBoon, context.Rank, null, null);
                result.Description = !string.IsNullOrEmpty(live)
                    ? live
                    : presentation.Description ?? string.Empty;
            }

            var rankFormat = string.IsNullOrEmpty(presentation.RankTextFormat)
                ? "Rank {0}"
                : presentation.RankTextFormat;
            result.RankText = presentation.RankBindings.Count > 0
                ? Resolve(rankFormat, presentation.RankBindings, context, result)
                : string.Format(rankFormat, context.Rank);

            AddBindings(result, "Card", presentation.Description, presentation.Bindings, context);
            AddBindings(result, "Rank", rankFormat, presentation.RankBindings, context);
        }

        private static void FillRelic(BoonPreview result, RelicDefinition relic, CardTextContext context)
        {
            result.RankText = string.Empty;
            result.Flavor = relic.FlavorText;
            var hasBindings = relic.Bindings.Count > 0 || relic.RankBindings.Count > 0;
            if (!hasBindings)
            {
                var live = ConditionalBoonCardText.Describe(relic, context.Rank, null, null);
                result.Description = !string.IsNullOrEmpty(live)
                    ? live
                    : relic.Description ?? string.Empty;
                return;
            }

            var useRankFormat = relic.RankMode == BoonRankMode.Absolute
                && !string.IsNullOrEmpty(relic.RankDescriptionFormat)
                && relic.RankBindings.Count > 0;
            if (useRankFormat)
            {
                result.Description = Resolve(relic.RankDescriptionFormat, relic.RankBindings, context, result);
            }
            else if (relic.Bindings.Count > 0)
            {
                result.Description = Resolve(relic.Description, relic.Bindings, context, result);
            }
            else
            {
                result.Description = relic.Description ?? string.Empty;
            }

            AddBindings(result, "Card", relic.Description, relic.Bindings, context);
            AddBindings(result, "Rank", relic.RankDescriptionFormat, relic.RankBindings, context);
        }

        private static string Resolve(
            string template,
            IReadOnlyList<CardValueBinding> bindings,
            CardTextContext context,
            BoonPreview into)
        {
            if (string.IsNullOrEmpty(template))
            {
                return string.Empty;
            }

            var resolved = Placeholder.Replace(template, match =>
            {
                if (!int.TryParse(match.Groups[1].Value, out var index)
                    || !TryFind(bindings, index, out var binding))
                {
                    if (!into.UnboundPlaceholders.Contains(match.Value))
                    {
                        into.UnboundPlaceholders.Add(match.Value);
                    }

                    return CardTextResolver.MissingValue;
                }

                if (IsLiveKind(binding.Kind))
                {
                    return LivePlaceholder;
                }

                if (!TryReadOffline(binding, context, out _))
                {
                    return CardTextResolver.MissingValue;
                }

                return CardTextResolver.Resolve("{" + index + "}", new[] { binding }, context);
            });

            return CardTextResolver.StripRichText(resolved);
        }

        private static void AddBindings(
            BoonPreview result,
            string scope,
            string template,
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

                var row = new BoonPreviewBinding
                {
                    Scope = scope,
                    Index = binding.Index,
                    Kind = binding.Kind,
                    Source = DescribeSource(binding),
                    Used = UsesPlaceholder(template, binding.Index),
                    NeedsLiveContext = IsLiveKind(binding.Kind),
                };

                if (row.NeedsLiveContext)
                {
                    row.Value = LivePlaceholder;
                }
                else if (!TryReadOffline(binding, context, out _))
                {
                    row.Value = CardTextResolver.MissingValue;
                }
                else
                {
                    row.Value = CardTextResolver.ResolvePlain(
                        "{" + binding.Index + "}",
                        new[] { binding },
                        context);
                }

                result.Bindings.Add(row);
            }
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

        private static bool TryReadOffline(CardValueBinding binding, CardTextContext context, out float value)
        {
            value = 0f;
            switch (binding.Kind)
            {
                case CardBindingKind.Effect:
                    var effects = context.Effects;
                    if (effects == null
                        || binding.EffectIndex < 0
                        || binding.EffectIndex >= effects.Count)
                    {
                        return false;
                    }

                    return CardNumberReader.TryRead(effects[binding.EffectIndex], binding.Slot, out value);
                case CardBindingKind.RankValue:
                    var values = context.RankValues;
                    var rank = context.Rank < 1 ? 1 : context.Rank;
                    if (values == null || rank < 1 || rank > values.Count)
                    {
                        return false;
                    }

                    value = values[rank - 1];
                    return true;
                case CardBindingKind.Rank:
                    value = context.Rank < 1 ? 1 : context.Rank;
                    return true;
                default:
                    return false;
            }
        }

        private static bool UsesPlaceholder(string template, int index)
        {
            return !string.IsNullOrEmpty(template) && template.Contains("{" + index + "}");
        }

        private static string DescribeSource(CardValueBinding binding)
        {
            switch (binding.Kind)
            {
                case CardBindingKind.Effect:
                    return binding.Slot > 0
                        ? "Effect " + binding.EffectIndex + " slot " + binding.Slot
                        : "Effect " + binding.EffectIndex;
                case CardBindingKind.RankValue:
                    return "Rank Value";
                case CardBindingKind.Rank:
                    return "Rank";
                case CardBindingKind.Stat:
                    return binding.Stat.ToString();
                case CardBindingKind.StatBefore:
                    return binding.Stat + " before";
                case CardBindingKind.StatAfter:
                    return binding.Stat + " after";
                case CardBindingKind.AbilityOutput:
                    return binding.AbilityOutput.ToString();
                case CardBindingKind.LiveManaStrikeCost:
                    return "Mana Strike Cost";
                default:
                    return binding.Kind.ToString();
            }
        }
    }
}
