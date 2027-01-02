using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Labels, rank-curve values, and set-scan text for the visual Workbench surfaces.
    /// </summary>
    public static class BoonWorkbenchVisuals
    {
        public static string ListMeta(BoonWorkbenchEntry entry)
        {
            if (entry == null)
            {
                return string.Empty;
            }

            if (entry.Kind != BoonKind.Relic)
            {
                return BoonWorkbenchKinds.Label(entry.Kind);
            }

            var tags = FormatTags(entry.Tags);
            if (!string.IsNullOrEmpty(tags))
            {
                return tags;
            }

            if (entry.Boon != null && entry.Boon.RankCap > 1)
            {
                return RankCapLabel(entry.Boon.RankCap);
            }

            if (entry.Asset is RelicDefinition relic && relic.Rule != BoonRuleId.None)
            {
                return ObjectNames.NicifyVariableName(relic.Rule.ToString());
            }

            return string.Empty;
        }

        public static int CompareListEntries(
            BoonWorkbenchEntry left,
            BoonWorkbenchEntry right,
            string sortField,
            bool ascending)
        {
            var order = CompareListKey(left, right, sortField);
            if (order == 0)
            {
                order = string.Compare(
                    left != null ? left.DisplayName : string.Empty,
                    right != null ? right.DisplayName : string.Empty,
                    StringComparison.OrdinalIgnoreCase);
            }

            return ascending ? order : -order;
        }

        public static string QuietSubtitle(BoonWorkbenchEntry entry, bool filteredOut)
        {
            if (entry == null)
            {
                return "Select a Boon";
            }

            var text = BoonWorkbenchKinds.Label(entry.Kind);
            if (!string.IsNullOrEmpty(entry.Id))
            {
                text += "  ·  " + entry.Id;
            }

            if (filteredOut)
            {
                text += "  ·  Filtered out of the list";
            }

            return text;
        }

        public static string RankModeLabel(BoonRankMode mode)
        {
            return mode == BoonRankMode.Absolute
                ? "Absolute. Each Rank replaces the previous value."
                : "Additive. Each Rank adds the effect again.";
        }

        public static string RankCapLabel(int rankCap)
        {
            return rankCap <= 0 ? "Uncapped" : "Rank Cap " + rankCap;
        }

        public static int PreviewRankCount(IBoon boon)
        {
            if (boon == null)
            {
                return 1;
            }

            return boon.RankCap > 0
                ? boon.RankCap
                : BoonWorkbenchPreview.DefaultUncappedPreviewRanks;
        }

        public static List<float> RankCurveValues(IBoon boon)
        {
            var values = new List<float>();
            if (boon == null)
            {
                return values;
            }

            var count = PreviewRankCount(boon);
            var authored = boon.RankValues;
            for (var rank = 1; rank <= count; rank++)
            {
                if (authored != null && authored.Count >= rank)
                {
                    values.Add(authored[rank - 1]);
                    continue;
                }

                if (boon.RankMode == BoonRankMode.Absolute)
                {
                    values.Add(0f);
                    continue;
                }

                values.Add(rank);
            }

            return values;
        }

        public static string FormatCurveValue(float value, BoonRankMode mode, bool authored)
        {
            if (!authored && mode == BoonRankMode.Additive)
            {
                return "×" + value.ToString("0.##");
            }

            if (Mathf.Abs(value) <= 1f && Mathf.Abs(value) > 0f)
            {
                return (value * 100f).ToString("0.##") + "%";
            }

            return value.ToString("0.##");
        }

        public static bool HasAuthoredRankValues(IBoon boon)
        {
            return boon != null && boon.RankValues != null && boon.RankValues.Count > 0;
        }

        public static void RuleParamLabels(BoonRuleId rule, out string primary, out string secondary)
        {
            primary = "Rule value";
            secondary = "Second rule value";
            switch (rule)
            {
                case BoonRuleId.Smite:
                    primary = "Mana spent";
                    break;
                case BoonRuleId.Settled:
                    primary = "Heal";
                    secondary = "Mana restored";
                    break;
                case BoonRuleId.DeepDraw:
                    primary = "Mana scale";
                    secondary = "Full-mana damage";
                    break;
                case BoonRuleId.Overload:
                    primary = "Maximum health drop";
                    secondary = "Cooldown added";
                    break;
                case BoonRuleId.EarnedBreath:
                    primary = "Mana restored";
                    break;
                case BoonRuleId.Gone:
                    primary = "Dash cooldown";
                    break;
                case BoonRuleId.Blink:
                    primary = "Mana spent";
                    secondary = "Invulnerability";
                    break;
                case BoonRuleId.TheBite:
                    secondary = "Heal scale";
                    break;
                case BoonRuleId.Returned:
                    primary = "Riposte value";
                    break;
                case BoonRuleId.NoPeace:
                    primary = "Heal";
                    break;
                case BoonRuleId.BloodUp:
                    primary = "Threshold";
                    break;
                case BoonRuleId.Seed:
                    primary = "Value";
                    break;
                case BoonRuleId.Kept:
                    primary = "Value";
                    break;
                case BoonRuleId.UntouchedForm:
                    primary = "Value";
                    break;
                case BoonRuleId.ThisGround:
                    primary = "Value";
                    break;
            }
        }

        public static bool RuleUsesPrimary(RelicDefinition relic)
        {
            if (relic == null || relic.Rule == BoonRuleId.None)
            {
                return false;
            }

            if (!Mathf.Approximately(relic.RulePrimary, 0f))
            {
                return true;
            }

            switch (relic.Rule)
            {
                case BoonRuleId.Smite:
                case BoonRuleId.Settled:
                case BoonRuleId.DeepDraw:
                case BoonRuleId.Overload:
                case BoonRuleId.EarnedBreath:
                case BoonRuleId.Gone:
                case BoonRuleId.Blink:
                case BoonRuleId.Returned:
                case BoonRuleId.NoPeace:
                case BoonRuleId.BloodUp:
                case BoonRuleId.Seed:
                case BoonRuleId.Kept:
                case BoonRuleId.UntouchedForm:
                case BoonRuleId.ThisGround:
                    return true;
                default:
                    return false;
            }
        }

        public static bool RuleUsesSecondary(RelicDefinition relic)
        {
            if (relic == null || relic.Rule == BoonRuleId.None)
            {
                return false;
            }

            if (!Mathf.Approximately(relic.RuleSecondary, 0f))
            {
                return true;
            }

            switch (relic.Rule)
            {
                case BoonRuleId.Settled:
                case BoonRuleId.DeepDraw:
                case BoonRuleId.Overload:
                case BoonRuleId.Blink:
                case BoonRuleId.TheBite:
                    return true;
                default:
                    return false;
            }
        }

        public static string EffectHeroValue(EffectTemplate effect)
        {
            if (effect == null)
            {
                return string.Empty;
            }

            var serialized = new SerializedObject(effect);
            var iterator = serialized.GetIterator();
            var enterChildren = true;
            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = true;
                if (iterator.name == "m_Script")
                {
                    continue;
                }

                if (iterator.propertyType == SerializedPropertyType.Float)
                {
                    return iterator.floatValue.ToString("0.##");
                }

                if (iterator.propertyType == SerializedPropertyType.Integer)
                {
                    return iterator.intValue.ToString();
                }
            }

            return string.Empty;
        }

        public static string ValidateIconText(bool hasIcon)
        {
            return hasIcon ? "—" : "Missing";
        }

        public static string ValidateTextState(string state)
        {
            return string.IsNullOrEmpty(state) || state == "OK" ? "—" : state;
        }

        public static string ValidateIssuesText(int errors, int warnings)
        {
            if (errors <= 0 && warnings <= 0)
            {
                return "—";
            }

            if (errors > 0)
            {
                return errors + (errors == 1 ? " error" : " errors")
                    + (warnings > 0 ? ", " + warnings + " warn" : string.Empty);
            }

            return warnings + " warn";
        }

        public static string ValidatePoolsText(int poolsCount)
        {
            if (poolsCount <= 0)
            {
                return "None";
            }

            return poolsCount == 1 ? "1 pool" : poolsCount + " pools";
        }

        public static int FindValueSpan(string text, string value, int startAt)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(value) || startAt >= text.Length)
            {
                return -1;
            }

            return text.IndexOf(value, startAt, StringComparison.Ordinal);
        }

        public static int ComparePoolRows(bool leftMember, string leftName, bool rightMember, string rightName)
        {
            if (leftMember != rightMember)
            {
                return leftMember ? -1 : 1;
            }

            return string.Compare(leftName, rightName, StringComparison.OrdinalIgnoreCase);
        }

        public static string PoolComposition(IReadOnlyList<BoonWorkbenchEntry> members)
        {
            if (members == null || members.Count == 0)
            {
                return "No members yet.";
            }

            var kinds = new Dictionary<string, int>();
            for (var i = 0; i < members.Count; i++)
            {
                var label = BoonWorkbenchKinds.Label(members[i].Kind);
                kinds[label] = kinds.ContainsKey(label) ? kinds[label] + 1 : 1;
            }

            var parts = new List<string>();
            foreach (var pair in kinds)
            {
                parts.Add(pair.Value + " " + pair.Key);
            }

            parts.Sort(StringComparer.OrdinalIgnoreCase);
            return string.Join("  ·  ", parts);
        }

        private static string FormatTags(IReadOnlyList<BuildTag> tags)
        {
            if (tags == null || tags.Count == 0)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            for (var i = 0; i < tags.Count; i++)
            {
                parts.Add(ObjectNames.NicifyVariableName(tags[i].ToString()));
            }

            return string.Join("  ·  ", parts);
        }

        private static int CompareListKey(BoonWorkbenchEntry left, BoonWorkbenchEntry right, string sortField)
        {
            if (left == null || right == null)
            {
                return left == right ? 0 : left == null ? -1 : 1;
            }

            if (string.Equals(sortField, "Rarity", StringComparison.Ordinal))
            {
                return left.Rarity.CompareTo(right.Rarity);
            }

            if (string.Equals(sortField, "Kind", StringComparison.Ordinal))
            {
                return left.Kind.CompareTo(right.Kind);
            }

            if (string.Equals(sortField, "Rank Cap", StringComparison.Ordinal))
            {
                return RankCapSortValue(left).CompareTo(RankCapSortValue(right));
            }

            return string.Compare(left.DisplayName, right.DisplayName, StringComparison.OrdinalIgnoreCase);
        }

        private static int RankCapSortValue(BoonWorkbenchEntry entry)
        {
            if (entry == null || entry.Boon == null)
            {
                return 0;
            }

            return entry.Boon.RankCap <= 0 ? int.MaxValue : entry.Boon.RankCap;
        }
    }
}
