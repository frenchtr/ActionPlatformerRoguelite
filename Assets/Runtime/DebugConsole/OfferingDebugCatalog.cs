#if UNITY_EDITOR || DEBUG
using System;
using System.Collections.Generic;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.DebugConsole
{
    public static class OfferingDebugCatalog
    {
        public static bool TryResolve(string query, out IOffering offering, out string error)
        {
            offering = null;
            error = null;
            if (string.IsNullOrWhiteSpace(query))
            {
                error = "Usage: offering.add <id>";
                return false;
            }

            var needle = query.Trim();
            var loaded = CollectLoaded();
            var idMatches = new List<IOffering>();
            var nameMatches = new List<IOffering>();
            for (var i = 0; i < loaded.Count; i++)
            {
                var candidate = loaded[i];
                if (string.Equals(OfferingIds.Of(candidate), needle, StringComparison.OrdinalIgnoreCase))
                {
                    idMatches.Add(candidate);
                }
                else if (string.Equals(candidate.DisplayName, needle, StringComparison.OrdinalIgnoreCase))
                {
                    nameMatches.Add(candidate);
                }
            }

            var matches = idMatches.Count > 0 ? idMatches : nameMatches;
            if (matches.Count == 0)
            {
                error = $"Offering '{needle}' not found.";
                return false;
            }

            if (matches.Count > 1)
            {
                error = $"Offering '{needle}' matches {matches.Count} assets: {DescribeMatches(matches)}.";
                return false;
            }

            offering = matches[0];
            return true;
        }

        public static string Describe(string filter)
        {
            var loaded = CollectLoaded();
            loaded.Sort(CompareById);
            var needle = string.IsNullOrWhiteSpace(filter) ? null : filter.Trim();
            var sb = new StringBuilder();
            var any = false;
            for (var i = 0; i < loaded.Count; i++)
            {
                var offering = loaded[i];
                var id = OfferingIds.Of(offering);
                var displayName = offering.DisplayName ?? string.Empty;
                if (needle != null
                    && id.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0
                    && displayName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                if (!any)
                {
                    sb.Append("offerings:");
                    any = true;
                }

                sb.Append('\n').Append(id).Append(" [").Append(offering.Kind).Append("] ").Append(displayName);
            }

            return any ? sb.ToString() : "offerings: (none)";
        }

        private static List<IOffering> CollectLoaded()
        {
            var loaded = new List<IOffering>();
            Append<OfferingDefinition>(loaded);
            Append<StatUpgradeOffering>(loaded);
            Append<WeaponDamageUpgradeOffering>(loaded);
            Append<AbilityCooldownUpgradeOffering>(loaded);
            Append<RelicDefinition>(loaded);
            Append<EvolutionDefinition>(loaded);
            return loaded;
        }

        private static void Append<T>(List<IOffering> loaded)
            where T : ScriptableObject
        {
            var found = Resources.FindObjectsOfTypeAll<T>();
            for (var i = 0; i < found.Length; i++)
            {
                if (found[i] is IOffering offering && !Contains(loaded, offering))
                {
                    loaded.Add(offering);
                }
            }
        }

        private static bool Contains(List<IOffering> loaded, IOffering offering)
        {
            for (var i = 0; i < loaded.Count; i++)
            {
                if (ReferenceEquals(loaded[i], offering))
                {
                    return true;
                }
            }

            return false;
        }

        private static int CompareById(IOffering left, IOffering right)
        {
            return string.Compare(OfferingIds.Of(left), OfferingIds.Of(right), StringComparison.OrdinalIgnoreCase);
        }

        private static string DescribeMatches(List<IOffering> matches)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < matches.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }

                var match = matches[i];
                sb.Append(OfferingIds.Of(match)).Append(" [").Append(match.Kind).Append(']');
            }

            return sb.ToString();
        }
    }
}
#endif
