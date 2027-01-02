using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    public enum BoonIssueSeverity
    {
        Error = 0,
        Warning = 1,
    }

    public sealed class BoonIssue
    {
        public BoonIssueSeverity Severity;
        public ScriptableObject BoonAsset;
        public ScriptableObject RelatedAsset;
        public string Message;
        public string FieldHint;
        public string BoonName;
    }

    /// <summary>
    /// Card text, partner asset, rank, requirement, and pool checks for authored Boons.
    /// </summary>
    public static class BoonWorkbenchValidator
    {
        private static readonly Regex Placeholder = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        public static List<BoonIssue> ValidateAll(BoonWorkbenchIndex index)
        {
            var issues = new List<BoonIssue>();
            if (index == null)
            {
                return issues;
            }

            for (var i = 0; i < index.Entries.Count; i++)
            {
                ValidateEntry(index, index.Entries[i], issues);
            }

            for (var i = 0; i < index.Presentations.Count; i++)
            {
                var presentation = index.Presentations[i];
                if (presentation == null)
                {
                    continue;
                }

                if (presentation.Template == null)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Error,
                        presentation,
                        null,
                        "Presentation has no template. Link it to a BoonTemplate or delete it."));
                }

                if (!index.IsInAnyCatalog(presentation))
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        presentation,
                        null,
                        "Presentation is not in any Boon Presentation Catalog."));
                }
            }

            return issues;
        }

        public static List<BoonIssue> Validate(BoonWorkbenchIndex index, ScriptableObject asset)
        {
            var issues = new List<BoonIssue>();
            if (index == null || asset == null)
            {
                return issues;
            }

            var entry = index.FindByAsset(asset);
            if (entry != null)
            {
                ValidateEntry(index, entry, issues);
                return issues;
            }

            var presentation = asset as BoonPresentation;
            if (presentation != null)
            {
                if (presentation.Template == null)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Error,
                        presentation,
                        null,
                        "Presentation has no template. Link it to a BoonTemplate or delete it."));
                }

                if (!index.IsInAnyCatalog(presentation))
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        presentation,
                        null,
                        "Presentation is not in any Boon Presentation Catalog."));
                }
            }

            return issues;
        }

        private static void ValidateEntry(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            List<BoonIssue> issues)
        {
            if (entry == null || entry.Asset == null)
            {
                return;
            }

            var asset = entry.Asset;
            var before = issues.Count;

            if (string.IsNullOrWhiteSpace(entry.Id))
            {
                issues.Add(Issue(BoonIssueSeverity.Error, asset, null, "Boon Id is empty."));
            }
            else
            {
                for (var i = 0; i < index.Entries.Count; i++)
                {
                    var other = index.Entries[i];
                    if (other == null || ReferenceEquals(other.Asset, asset))
                    {
                        continue;
                    }

                    if (string.Equals(other.Id, entry.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Error,
                            asset,
                            other.Asset,
                            "Id '" + entry.Id + "' is also used by '" + other.Asset.name + "'."));
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(entry.DisplayName))
            {
                issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Display name is empty."));
            }

            if (asset is BoonTemplate template)
            {
                ValidateTemplate(index, entry, template, issues);
            }
            else if (asset is RelicDefinition relic)
            {
                ValidateRelic(index, entry, relic, issues);
            }
            else if (asset is EvolutionDefinition evolution)
            {
                ValidateEvolution(index, entry, evolution, issues);
            }

            if (issues.Count == before)
            {
                return;
            }
        }

        private static void ValidateTemplate(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            BoonTemplate template,
            List<BoonIssue> issues)
        {
            var asset = (ScriptableObject)template;
            var presentations = index.PresentationsFor(template);
            if (presentations.Count == 0)
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Error,
                    asset,
                    null,
                    "No BoonPresentation links to this template. Use Create Presentation."));
            }
            else if (presentations.Count > 1)
            {
                var names = new StringBuilder();
                for (var i = 0; i < presentations.Count; i++)
                {
                    if (i > 0)
                    {
                        names.Append(", ");
                    }

                    names.Append(presentations[i].name);
                }

                issues.Add(Issue(
                    BoonIssueSeverity.Error,
                    asset,
                    presentations[0],
                    "Template has " + presentations.Count + " linked presentations (" + names + "). Keep one."));
            }

            if (presentations.Count > 0)
            {
                var presentation = presentations[0];
                if (string.IsNullOrWhiteSpace(presentation.DisplayName))
                {
                    issues.Add(Issue(BoonIssueSeverity.Warning, asset, presentation, "Presentation display name is empty."));
                }

                if (presentation.Icon == null)
                {
                    issues.Add(Issue(BoonIssueSeverity.Warning, asset, presentation, "Presentation has no icon."));
                }

                if (!index.IsInAnyCatalog(presentation))
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        asset,
                        presentation,
                        "Presentation is not in any Boon Presentation Catalog."));
                }

                ValidateCardText(
                    asset,
                    presentation,
                    "Description",
                    presentation.Description,
                    presentation.Bindings,
                    template.Effects.Count,
                    issues);

                ValidateCardText(
                    asset,
                    presentation,
                    "Rank text",
                    presentation.RankTextFormat,
                    presentation.RankBindings,
                    template.Effects.Count,
                    issues);

                if (!string.IsNullOrEmpty(presentation.RankDescriptionFormat))
                {
                    if (template.RankMode != BoonRankMode.Absolute)
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Warning,
                            asset,
                            presentation,
                            "Rank description format is ignored unless Rank Mode is Absolute."));
                    }

                    ValidateCardText(
                        asset,
                        presentation,
                        "Rank description",
                        presentation.RankDescriptionFormat,
                        presentation.RankBindings.Count > 0 ? presentation.RankBindings : presentation.Bindings,
                        template.Effects.Count,
                        issues);
                }
            }

            if (!HasAnyEffect(template.Effects))
            {
                issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Has no effects.", "effects"));
            }

            ValidateRanks(asset, template.RankMode, template.RankCap, template.RankValues, issues);

            if (template.RequiresBoon == (IBoon)template)
            {
                issues.Add(Issue(BoonIssueSeverity.Error, asset, null, "Required Boon points at this Boon itself."));
            }

            ValidateExcludedIds(index, entry, template.ExcludedIds, asset, issues);
            ValidatePrerequisites(index, entry, template.Prerequisites, issues);
            ValidateCycle(index, entry, issues);

            if (!index.IsInAnyProvider(asset))
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Warning,
                    asset,
                    null,
                    "Not in any provider pool. This Boon cannot be offered."));
            }
        }

        private static void ValidateRelic(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            RelicDefinition relic,
            List<BoonIssue> issues)
        {
            var asset = (ScriptableObject)relic;

            if (relic.Icon == null)
            {
                issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Has no icon."));
            }

            var hasEffects = HasAnyEffect(relic.Effects);
            var hasRule = relic.Rule != BoonRuleId.None;
            if (!hasEffects && !hasRule)
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Warning,
                    asset,
                    null,
                    "Has no effects and no Boon Rule.",
                    "rules"));
            }

            ValidateCardText(asset, asset, "Description", relic.Description, relic.Bindings, relic.Effects.Count, issues);
            if (!string.IsNullOrEmpty(relic.RankDescriptionFormat))
            {
                if (relic.RankMode != BoonRankMode.Absolute)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        asset,
                        null,
                        "Rank description format is ignored unless Rank Mode is Absolute."));
                }

                ValidateCardText(
                    asset,
                    asset,
                    "Rank description",
                    relic.RankDescriptionFormat,
                    relic.RankBindings.Count > 0 ? relic.RankBindings : relic.Bindings,
                    relic.Effects.Count,
                    issues);
            }

            ValidateRanks(asset, relic.RankMode, relic.RankCap, relic.RankValues, issues);
            ValidateExcludedIds(index, entry, ReadExcludedIds(asset), asset, issues);
            ValidatePrerequisites(index, entry, relic.Prerequisites, issues);
            ValidateCycle(index, entry, issues);

            if (!index.IsInAnyProvider(asset))
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Warning,
                    asset,
                    null,
                    "Not in any provider pool. This Boon cannot be offered."));
            }
        }

        private static void ValidateEvolution(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            EvolutionDefinition evolution,
            List<BoonIssue> issues)
        {
            var asset = (ScriptableObject)evolution;

            if (evolution.Icon == null)
            {
                issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Has no icon."));
            }

            if (string.IsNullOrWhiteSpace(evolution.Description))
            {
                issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Description is empty."));
            }

            if (!HasAnyEffect(evolution.Effects))
            {
                issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Has no effects.", "effects"));
            }

            if (!string.IsNullOrWhiteSpace(evolution.RequiredRelicId)
                && !index.ContainsId(evolution.RequiredRelicId))
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Error,
                    asset,
                    null,
                    "Required relic id '" + evolution.RequiredRelicId + "' does not match any Boon id."));
            }

            ValidatePrerequisites(index, entry, evolution.Prerequisites, issues);
            ValidateCycle(index, entry, issues);

            if (!index.IsInAnyProvider(asset))
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Warning,
                    asset,
                    null,
                    "Not in any provider pool. This Boon cannot be offered."));
            }
        }

        private static void ValidateCardText(
            ScriptableObject boonAsset,
            ScriptableObject relatedAsset,
            string label,
            string template,
            IReadOnlyList<CardValueBinding> bindings,
            int effectCount,
            List<BoonIssue> issues)
        {
            var textValid = CardTextResolver.TryValidate(template, bindings, effectCount, out var error);
            if (!textValid)
            {
                issues.Add(Issue(BoonIssueSeverity.Error, boonAsset, relatedAsset, label + ": " + error));
            }

            var seen = new HashSet<int>();
            if (bindings != null)
            {
                for (var i = 0; i < bindings.Count; i++)
                {
                    var binding = bindings[i];
                    if (binding == null)
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Warning,
                            boonAsset,
                            relatedAsset,
                            label + ": Binding entry " + i + " is empty."));
                        continue;
                    }

                    if (!seen.Add(binding.Index))
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Error,
                            boonAsset,
                            relatedAsset,
                            label + ": Binding index " + binding.Index + " is defined more than once."));
                    }

                    if (binding.Kind == CardBindingKind.Effect
                        && (binding.EffectIndex < 0 || binding.EffectIndex >= effectCount))
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Error,
                            boonAsset,
                            relatedAsset,
                            label + ": Binding {" + binding.Index + "} points at effect index "
                            + binding.EffectIndex + " but the Boon has " + effectCount + " effect(s)."));
                    }

                    if (!string.IsNullOrEmpty(template) && !PlaceholderUses(template, binding.Index))
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Warning,
                            boonAsset,
                            relatedAsset,
                            label + ": Binding {" + binding.Index + "} is not used in the text."));
                    }
                }
            }

            if (string.IsNullOrEmpty(template) || !textValid)
            {
                return;
            }

            var used = new HashSet<int>();
            foreach (Match match in Placeholder.Matches(template))
            {
                if (int.TryParse(match.Groups[1].Value, out var index))
                {
                    used.Add(index);
                }
            }

            foreach (var index in used)
            {
                var found = false;
                if (bindings != null)
                {
                    for (var i = 0; i < bindings.Count; i++)
                    {
                        if (bindings[i] != null && bindings[i].Index == index)
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Error,
                        boonAsset,
                        relatedAsset,
                        label + ": Placeholder {" + index + "} has no binding."));
                }
            }
        }

        private static void ValidateRanks(
            ScriptableObject asset,
            BoonRankMode mode,
            int rankCap,
            IReadOnlyList<float> values,
            List<BoonIssue> issues)
        {
            var count = values != null ? values.Count : 0;
            if (mode == BoonRankMode.Absolute)
            {
                if (rankCap <= 0)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        asset,
                        null,
                        "Rank Mode is Absolute but there is no rank cap. Ranks past the listed Rank Values fall back to the default."));
                }
                else if (count != rankCap)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Error,
                        asset,
                        null,
                        "Rank Mode is Absolute and needs one Rank Value per rank: cap is " + rankCap
                        + " but there are " + count + " Rank Value(s)."));
                }
            }
            else if (count > 0)
            {
                issues.Add(Issue(
                    BoonIssueSeverity.Warning,
                    asset,
                    null,
                    "Rank Values are ignored unless Rank Mode is Absolute."));
            }
        }

        private static void ValidateExcludedIds(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            IReadOnlyList<string> excludedIds,
            ScriptableObject asset,
            List<BoonIssue> issues)
        {
            if (excludedIds == null)
            {
                return;
            }

            for (var i = 0; i < excludedIds.Count; i++)
            {
                var id = excludedIds[i];
                if (string.IsNullOrWhiteSpace(id))
                {
                    issues.Add(Issue(BoonIssueSeverity.Warning, asset, null, "Excluded id list has an empty entry."));
                    continue;
                }

                if (string.Equals(id, entry.Id, StringComparison.Ordinal))
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        asset,
                        null,
                        "Excluded id list contains this Boon's own id '" + id + "'."));
                    continue;
                }

                if (!index.ContainsId(id))
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Error,
                        asset,
                        null,
                        "Excluded id '" + id + "' does not match any Boon id."));
                }
            }
        }

        private static IReadOnlyList<string> ReadExcludedIds(ScriptableObject asset)
        {
            var serialized = new SerializedObject(asset);
            var property = serialized.FindProperty("excludedIds");
            var values = new List<string>();
            if (property == null || !property.isArray)
            {
                return values;
            }

            for (var i = 0; i < property.arraySize; i++)
            {
                values.Add(property.GetArrayElementAtIndex(i).stringValue);
            }

            return values;
        }

        private static void ValidatePrerequisites(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            IReadOnlyList<OfferingPrerequisite> prerequisites,
            List<BoonIssue> issues)
        {
            if (prerequisites == null)
            {
                return;
            }

            for (var i = 0; i < prerequisites.Count; i++)
            {
                var prerequisite = prerequisites[i];
                if (prerequisite == null)
                {
                    issues.Add(Issue(
                        BoonIssueSeverity.Warning,
                        entry.Asset,
                        null,
                        "Prerequisite list has an empty entry at index " + i + "."));
                    continue;
                }

                if (prerequisite is OwnsPrerequisite owns)
                {
                    var required = owns.Required;
                    if (required == null)
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Error,
                            entry.Asset,
                            prerequisite,
                            "Owns prerequisite has no target asset."));
                    }
                    else if (ReferenceEquals(required, entry.Asset))
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Error,
                            entry.Asset,
                            prerequisite,
                            "Owns prerequisite points at this Boon itself."));
                    }
                    else if (index.FindByAsset(required) == null)
                    {
                        issues.Add(Issue(
                            BoonIssueSeverity.Warning,
                            entry.Asset,
                            prerequisite,
                            "Owns prerequisite points at '" + required.name + "', which is not a Boon."));
                    }
                }
            }
        }

        private static void ValidateCycle(
            BoonWorkbenchIndex index,
            BoonWorkbenchEntry entry,
            List<BoonIssue> issues)
        {
            var visited = new List<string> { entry.Asset.name };
            var current = entry.Asset;
            for (var depth = 0; depth < 32; depth++)
            {
                var next = NextRequirement(current);
                if (next == null)
                {
                    return;
                }

                if (ReferenceEquals(next, entry.Asset))
                {
                    visited.Add(entry.Asset.name);
                    issues.Add(Issue(
                        BoonIssueSeverity.Error,
                        entry.Asset,
                        null,
                        "Requirement cycle: " + string.Join(" -> ", visited) + "."));
                    return;
                }

                if (visited.Contains(next.name))
                {
                    return;
                }

                visited.Add(next.name);
                current = next;
            }
        }

        private static ScriptableObject NextRequirement(ScriptableObject asset)
        {
            if (asset is BoonTemplate template && template.RequiresBoon is ScriptableObject requiredBoon)
            {
                return requiredBoon;
            }

            OfferingPrerequisite[] prerequisites = null;
            if (asset is BoonTemplate templatePrereqs)
            {
                prerequisites = templatePrereqs.Prerequisites;
            }
            else if (asset is RelicDefinition relic)
            {
                prerequisites = relic.Prerequisites;
            }
            else if (asset is EvolutionDefinition evolution)
            {
                prerequisites = evolution.Prerequisites;
            }

            if (prerequisites == null)
            {
                return null;
            }

            for (var i = 0; i < prerequisites.Length; i++)
            {
                if (prerequisites[i] is OwnsPrerequisite owns && owns.Required != null)
                {
                    return owns.Required;
                }
            }

            return null;
        }

        private static bool PlaceholderUses(string template, int index)
        {
            foreach (Match match in Placeholder.Matches(template))
            {
                if (int.TryParse(match.Groups[1].Value, out var used) && used == index)
                {
                    return true;
                }
            }

            return false;
        }

        public static string FormatIssueRow(BoonIssue issue, BoonWorkbenchIndex index)
        {
            if (issue == null)
            {
                return string.Empty;
            }

            var name = ResolveBoonName(issue, index);
            var severity = issue.Severity == BoonIssueSeverity.Error ? "ERROR" : "WARN";
            if (string.IsNullOrEmpty(name))
            {
                return severity + "  " + issue.Message;
            }

            return severity + "  " + name + "  ·  " + issue.Message;
        }

        public static string ResolveBoonName(BoonIssue issue, BoonWorkbenchIndex index)
        {
            if (issue == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrEmpty(issue.BoonName))
            {
                return issue.BoonName;
            }

            if (index != null && issue.BoonAsset != null)
            {
                var entry = index.FindByAsset(issue.BoonAsset);
                if (entry != null && !string.IsNullOrEmpty(entry.DisplayName))
                {
                    return entry.DisplayName;
                }
            }

            if (issue.BoonAsset is IBoon boon && !string.IsNullOrEmpty(boon.DisplayName))
            {
                return boon.DisplayName;
            }

            if (issue.RelatedAsset is BoonPresentation presentation
                && !string.IsNullOrEmpty(presentation.DisplayName))
            {
                return presentation.DisplayName;
            }

            return issue.BoonAsset != null ? issue.BoonAsset.name : string.Empty;
        }

        public static string FieldHintFor(string message)
        {
            var text = message ?? string.Empty;
            if (text.IndexOf("icon", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "identity";
            }

            if (text.IndexOf("Display name", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Boon Id", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Id '", StringComparison.Ordinal) >= 0)
            {
                return "identity";
            }

            if (text.IndexOf("binding", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Placeholder", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Description", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Rank text", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Rank description", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Presentation", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "card";
            }

            if (text.IndexOf("effect", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "effects";
            }

            if (text.IndexOf("pool", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Catalog", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "pools";
            }

            if (text.IndexOf("Rank", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Rule", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Prerequisite", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("Excluded", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("cycle", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "rules";
            }

            return "identity";
        }

        private static bool HasAnyEffect(IReadOnlyList<EffectTemplate> effects)
        {
            if (effects == null)
            {
                return false;
            }

            for (var i = 0; i < effects.Count; i++)
            {
                if (effects[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static BoonIssue Issue(
            BoonIssueSeverity severity,
            ScriptableObject boonAsset,
            ScriptableObject relatedAsset,
            string message,
            string fieldHint = null)
        {
            var name = string.Empty;
            if (boonAsset is IBoon boon)
            {
                name = boon.DisplayName ?? string.Empty;
            }
            else if (boonAsset is BoonPresentation presentation)
            {
                name = presentation.DisplayName ?? presentation.name;
            }

            return new BoonIssue
            {
                Severity = severity,
                BoonAsset = boonAsset,
                RelatedAsset = relatedAsset,
                Message = message,
                FieldHint = string.IsNullOrEmpty(fieldHint) ? FieldHintFor(message) : fieldHint,
                BoonName = name,
            };
        }
    }
}
