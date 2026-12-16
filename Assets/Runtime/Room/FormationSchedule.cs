using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// One wave the schedule committed: the formation it picked, the share it was offered,
    /// and the prefabs it placed.
    /// </summary>
    public readonly struct PlannedWave
    {
        public PlannedWave(string formationName, int share, int spent, GameObject[] prefabs, bool elite)
        {
            this.FormationName = formationName ?? string.Empty;
            this.Share = share > 0 ? share : 0;
            this.Spent = spent > 0 ? spent : 0;
            this.Prefabs = prefabs ?? Array.Empty<GameObject>();
            this.Elite = elite;
        }

        public string FormationName { get; }

        public int Share { get; }

        public int Spent { get; }

        public GameObject[] Prefabs { get; }

        public bool Elite { get; }
    }

    /// <summary>
    /// Splits a room's spendable purse into a rising ramp of waves and fills each wave
    /// from the formation whose required core is the most expensive one that fits.
    /// When a ramp share is too small for a richer core the remaining purse can still buy,
    /// that share opens at the richer core cost so a tight room (TeachingHorde) can field it.
    /// An elite formation, one whose prefab carries <see cref="EliteMarker"/>, is used once.
    /// </summary>
    public static class FormationSchedule
    {
        public static PlannedWave[] Build(
            IReadOnlyList<Formation> formations,
            IReadOnlyList<SpawnTableEntry> catalog,
            int walletCurrent,
            int maximumBudget,
            int pointCount,
            Func<GameObject, bool> isElite = null)
        {
            var spendable = walletCurrent > 0 ? walletCurrent : 0;
            if (maximumBudget > 0 && maximumBudget < spendable)
            {
                spendable = maximumBudget;
            }

            var slotCap = WaveSpawnLayout.ResolveCount(int.MaxValue, pointCount);
            if (spendable <= 0 || slotCap <= 0 || formations == null || formations.Count == 0)
            {
                return Array.Empty<PlannedWave>();
            }

            var cheapest = CheapestCost(formations, catalog, isElite);
            if (cheapest <= 0)
            {
                return Array.Empty<PlannedWave>();
            }

            var perWave = slotCap * cheapest;
            var waveCount = (spendable + perWave - 1) / perWave;
            if (waveCount < 1)
            {
                waveCount = 1;
            }

            var weightSum = waveCount * (waveCount + 1) / 2;
            var remaining = spendable;
            var eliteUsed = false;
            var waves = new List<PlannedWave>(waveCount);
            for (var i = 0; i < waveCount && remaining > 0; i++)
            {
                var nominal = spendable * (i + 1) / weightSum;
                if (nominal <= 0)
                {
                    continue;
                }

                var share = nominal < remaining ? nominal : remaining;
                // A rising drip of 1-point shares can never field a cost-2 core. When the
                // remaining purse can afford a richer eligible core, open that share now.
                var richestCore = RichestAffordableCore(
                    formations,
                    catalog,
                    remaining,
                    slotCap,
                    eliteUsed,
                    isElite);
                if (richestCore > share && richestCore <= remaining)
                {
                    share = richestCore;
                }

                var wave = PlanShare(formations, catalog, share, slotCap, eliteUsed, isElite);
                if (wave.Spent <= 0)
                {
                    continue;
                }

                waves.Add(wave);
                remaining -= wave.Spent;
                if (wave.Elite)
                {
                    eliteUsed = true;
                }
            }

            while (remaining > 0)
            {
                var wave = PlanShare(formations, catalog, remaining, slotCap, eliteUsed, isElite);
                if (wave.Spent <= 0)
                {
                    break;
                }

                waves.Add(wave);
                remaining -= wave.Spent;
                if (wave.Elite)
                {
                    eliteUsed = true;
                }
            }

            return waves.ToArray();
        }

        public static bool IsElitePrefab(GameObject prefab)
        {
            return prefab != null && prefab.GetComponent<EliteMarker>() != null;
        }

        private static PlannedWave PlanShare(
            IReadOnlyList<Formation> formations,
            IReadOnlyList<SpawnTableEntry> catalog,
            int share,
            int slotCap,
            bool eliteUsed,
            Func<GameObject, bool> isElite)
        {
            var candidates = Eligible(formations, catalog, share, slotCap, eliteUsed, isElite);
            for (var c = 0; c < candidates.Count; c++)
            {
                var planned = Place(candidates[c], catalog, share, slotCap, isElite);
                if (planned.Spent > 0)
                {
                    return planned;
                }
            }

            return default;
        }

        private static PlannedWave Place(
            Formation formation,
            IReadOnlyList<SpawnTableEntry> catalog,
            int share,
            int slotCap,
            Func<GameObject, bool> isElite)
        {
            var members = formation.Members;
            var prefabs = new List<GameObject>(Math.Min(slotCap, 8));
            var spent = 0;
            var slots = 0;
            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (!member.Required)
                {
                    continue;
                }

                var cost = CostOf(catalog, member.Prefab);
                var copies = member.Ratio < 1 ? 1 : member.Ratio;
                for (var copy = 0; copy < copies; copy++)
                {
                    prefabs.Add(member.Prefab);
                    spent += cost;
                    slots++;
                }
            }

            var blocked = false;
            while (!blocked && slots < slotCap && spent < share)
            {
                var placed = false;
                for (var i = 0; i < members.Count && !blocked; i++)
                {
                    var member = members[i];
                    if (member.Required || member.Prefab == null)
                    {
                        continue;
                    }

                    var cost = CostOf(catalog, member.Prefab);
                    if (cost <= 0)
                    {
                        continue;
                    }

                    var copies = member.Ratio < 1 ? 1 : member.Ratio;
                    for (var copy = 0; copy < copies && !blocked; copy++)
                    {
                        if (slots >= slotCap || spent + cost > share)
                        {
                            blocked = true;
                            break;
                        }

                        prefabs.Add(member.Prefab);
                        spent += cost;
                        slots++;
                        placed = true;
                    }
                }

                if (!placed)
                {
                    break;
                }
            }

            if (spent <= 0)
            {
                return default;
            }

            return new PlannedWave(
                formation.name,
                share,
                spent,
                prefabs.ToArray(),
                IsEliteFormation(formation, isElite));
        }

        private static List<Formation> Eligible(
            IReadOnlyList<Formation> formations,
            IReadOnlyList<SpawnTableEntry> catalog,
            int share,
            int slotCap,
            bool eliteUsed,
            Func<GameObject, bool> isElite)
        {
            var picked = new List<Formation>();
            var costs = new List<int>();
            for (var i = 0; i < formations.Count; i++)
            {
                var formation = formations[i];
                if (formation == null)
                {
                    continue;
                }

                if (IsEliteFormation(formation, isElite) && eliteUsed)
                {
                    continue;
                }

                if (!TryCore(formation, catalog, out var coreCost, out var coreCount))
                {
                    continue;
                }

                if (coreCost > share || coreCount > slotCap)
                {
                    continue;
                }

                var insert = picked.Count;
                for (var p = 0; p < picked.Count; p++)
                {
                    if (coreCost > costs[p])
                    {
                        insert = p;
                        break;
                    }
                }

                picked.Insert(insert, formation);
                costs.Insert(insert, coreCost);
            }

            return picked;
        }

        private static int RichestAffordableCore(
            IReadOnlyList<Formation> formations,
            IReadOnlyList<SpawnTableEntry> catalog,
            int remaining,
            int slotCap,
            bool eliteUsed,
            Func<GameObject, bool> isElite)
        {
            var richest = 0;
            for (var i = 0; i < formations.Count; i++)
            {
                var formation = formations[i];
                if (formation == null)
                {
                    continue;
                }

                if (IsEliteFormation(formation, isElite) && eliteUsed)
                {
                    continue;
                }

                if (!TryCore(formation, catalog, out var coreCost, out var coreCount))
                {
                    continue;
                }

                if (coreCost <= 0 || coreCost > remaining || coreCount > slotCap)
                {
                    continue;
                }

                if (coreCost > richest)
                {
                    richest = coreCost;
                }
            }

            return richest;
        }

        private static bool TryCore(
            Formation formation,
            IReadOnlyList<SpawnTableEntry> catalog,
            out int coreCost,
            out int coreCount)
        {
            coreCost = 0;
            coreCount = 0;
            var members = formation.Members;
            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (!member.Required)
                {
                    continue;
                }

                if (member.Prefab == null)
                {
                    return false;
                }

                var cost = CostOf(catalog, member.Prefab);
                if (cost <= 0)
                {
                    return false;
                }

                var copies = member.Ratio < 1 ? 1 : member.Ratio;
                coreCost += cost * copies;
                coreCount += copies;
            }

            return true;
        }

        private static int CheapestCost(
            IReadOnlyList<Formation> formations,
            IReadOnlyList<SpawnTableEntry> catalog,
            Func<GameObject, bool> isElite)
        {
            var cheapest = CheapestIn(formations, catalog, isElite, skipEliteFormations: true);
            if (cheapest > 0)
            {
                return cheapest;
            }

            return CheapestIn(formations, catalog, isElite, skipEliteFormations: false);
        }

        private static int CheapestIn(
            IReadOnlyList<Formation> formations,
            IReadOnlyList<SpawnTableEntry> catalog,
            Func<GameObject, bool> isElite,
            bool skipEliteFormations)
        {
            var cheapest = 0;
            for (var i = 0; i < formations.Count; i++)
            {
                var formation = formations[i];
                if (formation == null)
                {
                    continue;
                }

                if (skipEliteFormations && IsEliteFormation(formation, isElite))
                {
                    continue;
                }

                var members = formation.Members;
                for (var m = 0; m < members.Count; m++)
                {
                    var cost = CostOf(catalog, members[m].Prefab);
                    if (cost <= 0)
                    {
                        continue;
                    }

                    if (cheapest == 0 || cost < cheapest)
                    {
                        cheapest = cost;
                    }
                }
            }

            return cheapest;
        }

        private static bool IsEliteFormation(Formation formation, Func<GameObject, bool> isElite)
        {
            if (formation == null || isElite == null)
            {
                return false;
            }

            var members = formation.Members;
            for (var i = 0; i < members.Count; i++)
            {
                var prefab = members[i].Prefab;
                if (prefab != null && isElite(prefab))
                {
                    return true;
                }
            }

            return false;
        }

        private static int CostOf(IReadOnlyList<SpawnTableEntry> catalog, GameObject prefab)
        {
            if (catalog == null || prefab == null)
            {
                return 0;
            }

            for (var i = 0; i < catalog.Count; i++)
            {
                if (catalog[i].Prefab == prefab)
                {
                    return catalog[i].Cost > 0 ? catalog[i].Cost : 0;
                }
            }

            return 0;
        }
    }
}
