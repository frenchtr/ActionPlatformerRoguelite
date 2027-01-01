using System;
using System.Collections.Generic;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Resolves a boon id or display name against assets already loaded in the player.
    /// </summary>
    public static class BoonAssetIndex
    {
        public static bool TryResolve(string query, out IBoon offering, out string error)
        {
            offering = null;
            error = null;
            if (string.IsNullOrWhiteSpace(query))
            {
                error = "Usage: boon.add <id>";
                return false;
            }

            var needle = query.Trim();
            var loaded = Collect();
            var idMatches = new List<IBoon>();
            var nameMatches = new List<IBoon>();
            for (var i = 0; i < loaded.Count; i++)
            {
                var candidate = loaded[i];
                if (string.Equals(BoonIds.Of(candidate), needle, StringComparison.OrdinalIgnoreCase))
                {
                    idMatches.Add(candidate);
                }
                else if (string.Equals(DisplayNameOf(candidate), needle, StringComparison.OrdinalIgnoreCase))
                {
                    nameMatches.Add(candidate);
                }
            }

            var matches = idMatches.Count > 0 ? idMatches : nameMatches;
            if (matches.Count == 0)
            {
                error = $"Boon '{needle}' not found.";
                return false;
            }

            if (matches.Count > 1)
            {
                error = $"Boon '{needle}' matches {matches.Count} assets: {DescribeMatches(matches)}.";
                return false;
            }

            offering = matches[0];
            return true;
        }

        public static List<IBoon> Collect()
        {
            var loaded = new List<IBoon>();
            Append<MaxHealthBoon>(loaded);
            Append<StatUpgradeBoon>(loaded);
            Append<WeaponDamageBoon>(loaded);
            Append<AbilityCooldownBoon>(loaded);
            Append<BoonTemplate>(loaded);
            Append<RelicDefinition>(loaded);
            Append<EvolutionDefinition>(loaded);
            return loaded;
        }

        private static string DisplayNameOf(IBoon candidate)
        {
            if (candidate is IBoonTemplate template
                && BoonPresentationIndex.TryGet(template, out var presentation))
            {
                return presentation.DisplayName;
            }

            return candidate.DisplayName;
        }

        private static void Append<T>(List<IBoon> loaded)
            where T : ScriptableObject
        {
            var found = Resources.FindObjectsOfTypeAll<T>();
            for (var i = 0; i < found.Length; i++)
            {
                if (found[i] is IBoon offering && !Contains(loaded, offering))
                {
                    loaded.Add(offering);
                }
            }
        }

        private static bool Contains(List<IBoon> loaded, IBoon offering)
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

        private static string DescribeMatches(List<IBoon> matches)
        {
            var sb = new StringBuilder();
            for (var i = 0; i < matches.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }

                var match = matches[i];
                sb.Append(BoonIds.Of(match)).Append(" [").Append(match.Kind).Append(']');
            }

            return sb.ToString();
        }
    }
}
