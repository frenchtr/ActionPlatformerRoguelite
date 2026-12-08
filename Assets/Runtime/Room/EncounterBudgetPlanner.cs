using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Spends a wave's available points on catalog entries, highest priority first.
    /// An elite room lifts enemies marked <c>EliteMarker</c> above every authored
    /// priority and still places each of them once when the wallet cannot pay.
    /// </summary>
    public static class EncounterBudgetPlanner
    {
        public const int ElitePriority = int.MaxValue;

        public static GameObject[] Plan(
            IReadOnlyList<EncounterPlanEntry> entries,
            int budget,
            int maxCount,
            System.Random random,
            bool eliteRoom = false,
            Func<GameObject, bool> isElite = null)
        {
            if (maxCount <= 0 || entries == null || entries.Count == 0)
            {
                return Array.Empty<GameObject>();
            }

            var planned = new List<GameObject>(Math.Min(maxCount, 8));
            var remaining = budget > 0 ? budget : 0;
            if (eliteRoom)
            {
                for (var i = 0; i < entries.Count && planned.Count < maxCount; i++)
                {
                    var entry = entries[i];
                    if (!IsElite(entry, isElite))
                    {
                        continue;
                    }

                    planned.Add(entry.Prefab);
                    var cost = entry.Cost > 0 ? entry.Cost : 0;
                    remaining = cost >= remaining ? 0 : remaining - cost;
                }
            }

            var tiers = CollectTiers(entries, eliteRoom, isElite);
            for (var tierIndex = 0; tierIndex < tiers.Count && planned.Count < maxCount; tierIndex++)
            {
                var tier = tiers[tierIndex];
                while (planned.Count < maxCount)
                {
                    var affordable = CollectAffordable(tier, remaining);
                    if (affordable.Count == 0)
                    {
                        break;
                    }

                    if (random == null)
                    {
                        throw new ArgumentNullException(nameof(random));
                    }

                    var pick = affordable[random.Next(affordable.Count)];
                    planned.Add(pick.Prefab);
                    remaining -= pick.Cost;
                }
            }

            return planned.ToArray();
        }

        public static int EffectivePriority(
            EncounterPlanEntry entry,
            bool eliteRoom,
            Func<GameObject, bool> isElite)
        {
            if (eliteRoom && IsElite(entry, isElite))
            {
                return ElitePriority;
            }

            return entry.Priority;
        }

        private static bool IsElite(EncounterPlanEntry entry, Func<GameObject, bool> isElite)
        {
            return entry.Prefab != null && isElite != null && isElite(entry.Prefab);
        }

        private static List<List<EncounterPlanEntry>> CollectTiers(
            IReadOnlyList<EncounterPlanEntry> entries,
            bool eliteRoom,
            Func<GameObject, bool> isElite)
        {
            var ordered = new List<EncounterPlanEntry>();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.Prefab == null || entry.Cost <= 0)
                {
                    continue;
                }

                if (eliteRoom && IsElite(entry, isElite))
                {
                    continue;
                }

                ordered.Add(entry);
            }

            ordered.Sort((a, b) => b.Priority.CompareTo(a.Priority));
            var tiers = new List<List<EncounterPlanEntry>>();
            for (var i = 0; i < ordered.Count; i++)
            {
                if (tiers.Count == 0 || tiers[tiers.Count - 1][0].Priority != ordered[i].Priority)
                {
                    tiers.Add(new List<EncounterPlanEntry>());
                }

                tiers[tiers.Count - 1].Add(ordered[i]);
            }

            return tiers;
        }

        private static List<EncounterPlanEntry> CollectAffordable(
            List<EncounterPlanEntry> tier,
            int remaining)
        {
            var affordable = new List<EncounterPlanEntry>();
            for (var i = 0; i < tier.Count; i++)
            {
                if (tier[i].Cost <= remaining)
                {
                    affordable.Add(tier[i]);
                }
            }

            return affordable;
        }
    }
}
