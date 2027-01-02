using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Editor
{
    /// <summary>
    /// Fresh-run offer rates, shop price, and rank payoff for the Tune sheet.
    /// Uses the live offering recipes, slot rules, composite pools, and price table.
    /// </summary>
    public static class BoonWorkbenchOfferMath
    {
        public const string HordePoolPath = "Assets/Runtime/Content/Offerings/Composite Offering Pool.asset";
        public const string ElitePoolPath = "Assets/Runtime/Content/Offerings/Elite Composite Offering Pool.asset";
        public const string BossPoolPath = "Assets/Runtime/Content/Offerings/Boss Composite Offering Pool.asset";
        public const string PriceTablePath = "Assets/Runtime/Content/Shops/Shop Price Table.asset";

        public static List<IBoon> CollectPoolBoons(string poolPath, BoonWorkbenchIndex index)
        {
            var boons = new List<IBoon>();
            var pool = AssetDatabase.LoadAssetAtPath<CompositeOfferingPool>(poolPath);
            if (pool == null || index == null)
            {
                return boons;
            }

            var serialized = new SerializedObject(pool);
            var providers = serialized.FindProperty("providers");
            if (providers == null || !providers.isArray)
            {
                return boons;
            }

            var seen = new HashSet<IBoon>();
            for (var i = 0; i < providers.arraySize; i++)
            {
                var provider = providers.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableObject;
                if (provider == null)
                {
                    continue;
                }

                for (var p = 0; p < index.Providers.Count; p++)
                {
                    var poolRef = index.Providers[p];
                    if (!ReferenceEquals(poolRef.Provider, provider))
                    {
                        continue;
                    }

                    var references = index.ReferencesInProvider(poolRef);
                    for (var r = 0; r < references.Count; r++)
                    {
                        if (references[r] is IBoon boon && seen.Add(boon))
                        {
                            boons.Add(boon);
                        }
                    }
                }
            }

            return boons;
        }

        public static Dictionary<IBoon, float> CollectPoolWeights(string poolPath, BoonWorkbenchIndex index)
        {
            var weights = new Dictionary<IBoon, float>();
            var pool = AssetDatabase.LoadAssetAtPath<CompositeOfferingPool>(poolPath);
            if (pool == null || index == null)
            {
                return weights;
            }

            var serialized = new SerializedObject(pool);
            var providers = serialized.FindProperty("providers");
            if (providers == null || !providers.isArray)
            {
                return weights;
            }

            for (var i = 0; i < providers.arraySize; i++)
            {
                var provider = providers.GetArrayElementAtIndex(i).objectReferenceValue as ScriptableObject;
                if (provider == null)
                {
                    continue;
                }

                for (var p = 0; p < index.Providers.Count; p++)
                {
                    var poolRef = index.Providers[p];
                    if (!ReferenceEquals(poolRef.Provider, provider))
                    {
                        continue;
                    }

                    var source = provider as IBoonWeightSource;
                    var references = index.ReferencesInProvider(poolRef);
                    for (var r = 0; r < references.Count; r++)
                    {
                        if (references[r] is IBoon boon && !weights.ContainsKey(boon))
                        {
                            weights[boon] = source != null ? source.GetWeight(boon) : 1f;
                        }
                    }
                }
            }

            return weights;
        }

        public static float AppearRate(IBoon target, IReadOnlyList<IBoon> pool, OfferingEncounter encounter)
        {
            return AppearRate(target, pool, encounter, null);
        }

        public static float AppearRate(
            IBoon target,
            IReadOnlyList<IBoon> pool,
            OfferingEncounter encounter,
            IReadOnlyDictionary<IBoon, float> weights)
        {
            if (target == null || pool == null || pool.Count == 0)
            {
                return 0f;
            }

            var groups = CountGroups(pool, weights);
            var targetGroup = GroupOf(target, weights);
            var targetPresent = false;
            for (var i = 0; i < pool.Count; i++)
            {
                if (ReferenceEquals(pool[i], target))
                {
                    targetPresent = true;
                    break;
                }
            }

            if (!targetPresent)
            {
                return 0f;
            }

            return AppearFromGroups(0, groups, true, targetGroup, OfferingRecipes.For(encounter), encounter);
        }

        public static int ShopPrice(IBoon boon, int rank)
        {
            var table = AssetDatabase.LoadAssetAtPath<ShopPriceTable>(PriceTablePath);
            if (table == null || boon == null)
            {
                return 0;
            }

            return table.GetPrice(OfferingChoice.FromBoon(boon), rank < 1 ? 1 : rank);
        }

        public static string FormatRate(float rate)
        {
            if (rate <= 0f)
            {
                return "—";
            }

            return (rate * 100f).ToString("0.0") + "%";
        }

        public static string RankPayoff(IBoon boon)
        {
            var values = BoonWorkbenchVisuals.RankCurveValues(boon);
            if (values.Count == 0)
            {
                return "—";
            }

            var authored = BoonWorkbenchVisuals.HasAuthoredRankValues(boon);
            var mode = boon != null ? boon.RankMode : BoonRankMode.Additive;
            var first = BoonWorkbenchVisuals.FormatCurveValue(values[0], mode, authored);
            if (values.Count == 1)
            {
                return first;
            }

            var last = BoonWorkbenchVisuals.FormatCurveValue(values[values.Count - 1], mode, authored);
            return first + " → " + last;
        }

        public static float RankOneValue(IBoon boon)
        {
            var values = BoonWorkbenchVisuals.RankCurveValues(boon);
            if (values.Count > 0 && BoonWorkbenchVisuals.HasAuthoredRankValues(boon))
            {
                return values[0];
            }

            if (boon is RelicDefinition relic && relic.Rule != BoonRuleId.None)
            {
                return relic.RulePrimary;
            }

            return values.Count > 0 ? values[0] : 0f;
        }

        public static string GoldPerValue(int price, float rankOne)
        {
            if (price <= 0 || Mathf.Approximately(rankOne, 0f))
            {
                return "—";
            }

            var displayed = Mathf.Abs(rankOne) <= 1f ? rankOne * 100f : rankOne;
            return (price / Mathf.Abs(displayed)).ToString("0.##");
        }

        public static float DealExpectedGold(IReadOnlyList<IBoon> pool, OfferingEncounter encounter)
        {
            return DealExpectedGold(pool, encounter, null);
        }

        public static float DealExpectedGold(
            IReadOnlyList<IBoon> pool,
            OfferingEncounter encounter,
            IReadOnlyDictionary<IBoon, float> weights)
        {
            var groups = CountGroups(pool, weights);
            if (groups.Count == 0)
            {
                return 0f;
            }

            return GoldFromGroups(0, groups, OfferingRecipes.For(encounter), encounter);
        }

        public static Dictionary<BoonRarity, float> DealExpectedRarities(
            IReadOnlyList<IBoon> pool,
            OfferingEncounter encounter)
        {
            return DealExpectedRarities(pool, encounter, null);
        }

        public static Dictionary<BoonRarity, float> DealExpectedRarities(
            IReadOnlyList<IBoon> pool,
            OfferingEncounter encounter,
            IReadOnlyDictionary<IBoon, float> weights)
        {
            var expected = new Dictionary<BoonRarity, float>();
            var groups = CountGroups(pool, weights);
            if (groups.Count == 0)
            {
                return expected;
            }

            RarityFromGroups(0, groups, OfferingRecipes.For(encounter), encounter, expected, 1f);
            return expected;
        }

        private static Dictionary<int, int> CountClasses(IReadOnlyList<IBoon> pool)
        {
            var classes = new Dictionary<int, int>();
            if (pool == null)
            {
                return classes;
            }

            for (var i = 0; i < pool.Count; i++)
            {
                var boon = pool[i];
                if (boon == null)
                {
                    continue;
                }

                var key = ClassOf(boon);
                classes[key] = classes.ContainsKey(key) ? classes[key] + 1 : 1;
            }

            return classes;
        }

        private static float AppearFrom(
            int slotIndex,
            Dictionary<int, int> counts,
            bool targetAvailable,
            int targetClass,
            OfferingSlot[] slots,
            OfferingEncounter encounter)
        {
            if (!targetAvailable || slots == null || slotIndex >= slots.Length)
            {
                return 0f;
            }

            var slot = slots[slotIndex];
            var legal = 0;
            foreach (var pair in counts)
            {
                if (pair.Value > 0 && ClassAllows(pair.Key, slot, encounter))
                {
                    legal += pair.Value;
                }
            }

            if (legal <= 0)
            {
                return AppearFrom(slotIndex + 1, counts, targetAvailable, targetClass, slots, encounter);
            }

            var appear = 0f;
            var keys = new List<int>(counts.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var count = counts[key];
                if (count <= 0 || !ClassAllows(key, slot, encounter))
                {
                    continue;
                }

                var pick = count / (float)legal;
                if (key == targetClass && targetAvailable)
                {
                    var targetPick = 1f / legal;
                    appear += targetPick;
                    counts[key] = count - 1;
                    appear += (pick - targetPick) * AppearFrom(
                        slotIndex + 1,
                        counts,
                        true,
                        targetClass,
                        slots,
                        encounter);
                    counts[key] = count;
                }
                else
                {
                    counts[key] = count - 1;
                    appear += pick * AppearFrom(
                        slotIndex + 1,
                        counts,
                        targetAvailable,
                        targetClass,
                        slots,
                        encounter);
                    counts[key] = count;
                }
            }

            return appear;
        }

        private static float GoldFrom(
            int slotIndex,
            Dictionary<int, int> counts,
            OfferingSlot[] slots,
            OfferingEncounter encounter)
        {
            if (slots == null || slotIndex >= slots.Length)
            {
                return 0f;
            }

            var slot = slots[slotIndex];
            var legal = LegalCount(counts, slot, encounter);
            if (legal <= 0)
            {
                return GoldFrom(slotIndex + 1, counts, slots, encounter);
            }

            var expected = 0f;
            var keys = new List<int>(counts.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var count = counts[key];
                if (count <= 0 || !ClassAllows(key, slot, encounter))
                {
                    continue;
                }

                var pick = count / (float)legal;
                counts[key] = count - 1;
                expected += pick * (ClassPrice(key) + GoldFrom(slotIndex + 1, counts, slots, encounter));
                counts[key] = count;
            }

            return expected;
        }

        private static void RarityFrom(
            int slotIndex,
            Dictionary<int, int> counts,
            OfferingSlot[] slots,
            OfferingEncounter encounter,
            Dictionary<BoonRarity, float> expected,
            float pathWeight)
        {
            if (slots == null || slotIndex >= slots.Length || pathWeight <= 0f)
            {
                return;
            }

            var slot = slots[slotIndex];
            var legal = LegalCount(counts, slot, encounter);
            if (legal <= 0)
            {
                RarityFrom(slotIndex + 1, counts, slots, encounter, expected, pathWeight);
                return;
            }

            var keys = new List<int>(counts.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var count = counts[key];
                if (count <= 0 || !ClassAllows(key, slot, encounter))
                {
                    continue;
                }

                var pick = count / (float)legal;
                var rarity = (BoonRarity)(key / 2);
                expected[rarity] = (expected.ContainsKey(rarity) ? expected[rarity] : 0f) + (pathWeight * pick);
                counts[key] = count - 1;
                RarityFrom(slotIndex + 1, counts, slots, encounter, expected, pathWeight * pick);
                counts[key] = count;
            }
        }

        private static int LegalCount(Dictionary<int, int> counts, OfferingSlot slot, OfferingEncounter encounter)
        {
            var legal = 0;
            foreach (var pair in counts)
            {
                if (pair.Value > 0 && ClassAllows(pair.Key, slot, encounter))
                {
                    legal += pair.Value;
                }
            }

            return legal;
        }

        private static int ClassPrice(int key)
        {
            var rarity = (BoonRarity)(key / 2);
            var last = (key % 2) == 1;
            return ShopPrice(new ClassBoon(rarity, last ? 1 : 4), 1);
        }

        private static int ClassOf(IBoon boon)
        {
            var last = boon.RankCap > 0 && boon.RankCap <= 1 ? 1 : 0;
            return ((int)boon.Rarity * 2) + last;
        }

        private static float WeightOf(IBoon boon, IReadOnlyDictionary<IBoon, float> weights)
        {
            if (boon == null)
            {
                return 0f;
            }

            if (weights != null && weights.TryGetValue(boon, out var weight))
            {
                return weight < 0f ? 0f : weight;
            }

            return 1f;
        }

        private static long GroupOf(IBoon boon, IReadOnlyDictionary<IBoon, float> weights)
        {
            var quantized = (int)Math.Round(WeightOf(boon, weights) * 1000f);
            return ((long)ClassOf(boon) * 100000L) + quantized;
        }

        private static Dictionary<long, int> CountGroups(
            IReadOnlyList<IBoon> pool,
            IReadOnlyDictionary<IBoon, float> weights)
        {
            var groups = new Dictionary<long, int>();
            if (pool == null)
            {
                return groups;
            }

            for (var i = 0; i < pool.Count; i++)
            {
                var boon = pool[i];
                if (boon == null || WeightOf(boon, weights) <= 0f)
                {
                    continue;
                }

                var key = GroupOf(boon, weights);
                groups[key] = groups.ContainsKey(key) ? groups[key] + 1 : 1;
            }

            return groups;
        }

        private static int GroupClass(long key)
        {
            return (int)(key / 100000L);
        }

        private static float GroupWeight(long key)
        {
            return (key % 100000L) / 1000f;
        }

        private static float LegalWeight(Dictionary<long, int> groups, OfferingSlot slot, OfferingEncounter encounter)
        {
            var legal = 0f;
            foreach (var pair in groups)
            {
                if (pair.Value > 0 && ClassAllows(GroupClass(pair.Key), slot, encounter))
                {
                    legal += pair.Value * GroupWeight(pair.Key);
                }
            }

            return legal;
        }

        private static float AppearFromGroups(
            int slotIndex,
            Dictionary<long, int> groups,
            bool targetAvailable,
            long targetGroup,
            OfferingSlot[] slots,
            OfferingEncounter encounter)
        {
            if (!targetAvailable || slots == null || slotIndex >= slots.Length)
            {
                return 0f;
            }

            var slot = slots[slotIndex];
            var legal = LegalWeight(groups, slot, encounter);
            if (legal <= 0f)
            {
                return AppearFromGroups(slotIndex + 1, groups, targetAvailable, targetGroup, slots, encounter);
            }

            var appear = 0f;
            var keys = new List<long>(groups.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var count = groups[key];
                if (count <= 0 || !ClassAllows(GroupClass(key), slot, encounter))
                {
                    continue;
                }

                var pick = (count * GroupWeight(key)) / legal;
                if (key == targetGroup && targetAvailable)
                {
                    var targetPick = GroupWeight(key) / legal;
                    appear += targetPick;
                    groups[key] = count - 1;
                    appear += (pick - targetPick) * AppearFromGroups(
                        slotIndex + 1,
                        groups,
                        true,
                        targetGroup,
                        slots,
                        encounter);
                    groups[key] = count;
                }
                else
                {
                    groups[key] = count - 1;
                    appear += pick * AppearFromGroups(
                        slotIndex + 1,
                        groups,
                        targetAvailable,
                        targetGroup,
                        slots,
                        encounter);
                    groups[key] = count;
                }
            }

            return appear;
        }

        private static float GoldFromGroups(
            int slotIndex,
            Dictionary<long, int> groups,
            OfferingSlot[] slots,
            OfferingEncounter encounter)
        {
            if (slots == null || slotIndex >= slots.Length)
            {
                return 0f;
            }

            var slot = slots[slotIndex];
            var legal = LegalWeight(groups, slot, encounter);
            if (legal <= 0f)
            {
                return GoldFromGroups(slotIndex + 1, groups, slots, encounter);
            }

            var expected = 0f;
            var keys = new List<long>(groups.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var count = groups[key];
                if (count <= 0 || !ClassAllows(GroupClass(key), slot, encounter))
                {
                    continue;
                }

                var pick = (count * GroupWeight(key)) / legal;
                groups[key] = count - 1;
                expected += pick * (ClassPrice(GroupClass(key)) + GoldFromGroups(slotIndex + 1, groups, slots, encounter));
                groups[key] = count;
            }

            return expected;
        }

        private static void RarityFromGroups(
            int slotIndex,
            Dictionary<long, int> groups,
            OfferingSlot[] slots,
            OfferingEncounter encounter,
            Dictionary<BoonRarity, float> expected,
            float pathWeight)
        {
            if (slots == null || slotIndex >= slots.Length || pathWeight <= 0f)
            {
                return;
            }

            var slot = slots[slotIndex];
            var legal = LegalWeight(groups, slot, encounter);
            if (legal <= 0f)
            {
                RarityFromGroups(slotIndex + 1, groups, slots, encounter, expected, pathWeight);
                return;
            }

            var keys = new List<long>(groups.Keys);
            for (var i = 0; i < keys.Count; i++)
            {
                var key = keys[i];
                var count = groups[key];
                if (count <= 0 || !ClassAllows(GroupClass(key), slot, encounter))
                {
                    continue;
                }

                var pick = (count * GroupWeight(key)) / legal;
                var rarity = (BoonRarity)(GroupClass(key) / 2);
                expected[rarity] = (expected.ContainsKey(rarity) ? expected[rarity] : 0f) + (pathWeight * pick);
                groups[key] = count - 1;
                RarityFromGroups(slotIndex + 1, groups, slots, encounter, expected, pathWeight * pick);
                groups[key] = count;
            }
        }

        private static bool ClassAllows(int key, OfferingSlot slot, OfferingEncounter encounter)
        {
            var rarity = (BoonRarity)(key / 2);
            var last = (key % 2) == 1;
            return OfferingSlotRules.Allows(new ClassBoon(rarity, last ? 1 : 4), 1, slot, encounter, null);
        }

        private sealed class ClassBoon : IBoon
        {
            public ClassBoon(BoonRarity rarity, int rankCap)
            {
                this.Rarity = rarity;
                this.RankCap = rankCap;
            }

            public string Id => string.Empty;
            public string DisplayName => string.Empty;
            public string Description => string.Empty;
            public Sprite Icon => null;
            public BoonKind Kind => BoonKind.Relic;
            public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();
            public BoonRarity Rarity { get; }
            public int RankCap { get; }

            public bool CanApply(Domain.Runs.IRunHost host) => true;

            public void Apply(Domain.Runs.IRunHost host)
            {
            }
        }
    }
}
