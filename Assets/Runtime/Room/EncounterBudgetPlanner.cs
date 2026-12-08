using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Spends a wave budget on catalog entries. Guarantees are reserved first when
    /// requested. The rest of the budget buys a random affordable non-guaranteed entry
    /// until nothing fits or the spawn-point cap is reached.
    /// </summary>
    public static class EncounterBudgetPlanner
    {
        public static GameObject[] Plan(
            IReadOnlyList<EncounterPlanEntry> entries,
            int budget,
            bool applyGuarantees,
            int maxCount,
            System.Random random)
        {
            if (maxCount <= 0 || entries == null || entries.Count == 0)
            {
                return Array.Empty<GameObject>();
            }

            var planned = new List<GameObject>(Math.Min(maxCount, 8));
            var remaining = budget > 0 ? budget : 0;

            if (applyGuarantees)
            {
                for (var i = 0; i < entries.Count && planned.Count < maxCount; i++)
                {
                    var entry = entries[i];
                    if (!entry.GuaranteeSpawn || entry.Prefab == null)
                    {
                        continue;
                    }

                    planned.Add(entry.Prefab);
                    var cost = entry.Cost > 0 ? entry.Cost : 0;
                    remaining = cost >= remaining ? 0 : remaining - cost;
                }
            }

            while (planned.Count < maxCount)
            {
                var affordable = CollectAffordable(entries, remaining);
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

            return planned.ToArray();
        }

        private static List<EncounterPlanEntry> CollectAffordable(
            IReadOnlyList<EncounterPlanEntry> entries,
            int remaining)
        {
            var affordable = new List<EncounterPlanEntry>();
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry.GuaranteeSpawn || entry.Prefab == null || entry.Cost <= 0)
                {
                    continue;
                }

                if (entry.Cost <= remaining)
                {
                    affordable.Add(entry);
                }
            }

            return affordable;
        }
    }
}
