using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Builds a Home → N mid rooms → Boss → Home encounter chain with gates between every pair.
    /// TeachingHorde may only be chosen as the first mid-room scene; a future director will
    /// inject it for first runs once it is removed from the default recipe pool.
    /// </summary>
    public static class EncounterChainBuilder
    {
        public const int MaxConsecutiveSameType = 3;

        private static readonly RoomType[] MidPoolTypes =
        {
            RoomType.Horde,
            RoomType.Elite,
            RoomType.Shop,
            RoomType.Rest,
            RoomType.Event,
        };

        public static EncounterChainEntry[] Build(
            RunRoomSequenceRecipe recipe,
            Random random,
            IRoomSequenceWeightDirector director = null,
            object runState = null)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            random ??= new Random();

            var midCount = Mathf.Max(1, recipe.MidRoomCount);
            var chosen = new List<RoomType>(midCount);
            var sceneByType = BuildSceneLookup(recipe);
            var baseWeights = BuildBaseWeights(recipe);

            // First mid is always a normal combat/economy beat (tutorial / linear teach).
            chosen.Add(PickWeightedMid(recipe, director, runState, baseWeights, chosen, midIndex: 0, random));

            while (chosen.Count < midCount)
            {
                var remaining = midCount - chosen.Count;
                var minStretch = recipe.MinPathStretch;
                var maxStretch = recipe.MaxPathStretch;

                // Crossroads + at least minStretch combat/economy rooms, else fill pre-boss window.
                if (remaining >= 1 + minStretch)
                {
                    var stretchCap = Mathf.Min(maxStretch, remaining - 1);
                    var intensity = runState is RoomPacingPortrait live ? Mathf.Clamp01(live.Intensity) : 0f;
                    var stretch = ChoosePathStretch(random, minStretch, stretchCap, intensity);
                    chosen.Add(RoomType.Crossroads);
                    for (var s = 0; s < stretch && chosen.Count < midCount; s++)
                    {
                        chosen.Add(
                            PickWeightedMid(
                                recipe,
                                director,
                                runState,
                                baseWeights,
                                chosen,
                                midIndex: chosen.Count,
                                random));
                    }
                }
                else
                {
                    while (chosen.Count < midCount)
                    {
                        chosen.Add(
                            PickWeightedMid(
                                recipe,
                                director,
                                runState,
                                baseWeights,
                                chosen,
                                midIndex: chosen.Count,
                                random));
                    }
                }
            }

            return AssembleChain(recipe, chosen, sceneByType, random);
        }

        /// <summary>
        /// (Gate, encounter room) × <paramref name="roomCount"/> + Gate + Boss + Gate.
        /// The trailing gate is the boss's east exit, so it can load during the fight.
        /// Rooms use the recipe weights and do not insert Crossroads. Scene index starts
        /// after the scripted run so TeachingHorde stays first-mid only.
        /// </summary>
        public static EncounterChainEntry[] BuildEndlessSegment(
            RunRoomSequenceRecipe recipe,
            Random random,
            int roomCount,
            IRoomSequenceWeightDirector director = null,
            object runState = null)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            random ??= new Random();

            var count = Mathf.Max(1, roomCount);
            var midIndexOffset = Mathf.Max(1, recipe.MidRoomCount);
            var chosen = ChooseEndlessRooms(
                recipe,
                random,
                count,
                midIndexOffset,
                director,
                runState);
            return AssembleEndlessSegment(
                recipe,
                chosen,
                BuildSceneLookup(recipe),
                random,
                midIndexOffset);
        }

        /// <summary>
        /// Entry count for (Gate, Room)×N + Gate + Boss + Gate.
        /// </summary>
        public static int EndlessSegmentEntryCount(int roomCount)
        {
            var rooms = Mathf.Max(1, roomCount);
            return (rooms * 2) + 3;
        }

        /// <summary>
        /// (Room, Gate)×N + Boss + Gate. Used when the previous boss's exit gate
        /// is already in the chain and must stay loaded.
        /// </summary>
        public static EncounterChainEntry[] BuildEndlessContinuation(
            RunRoomSequenceRecipe recipe,
            Random random,
            int roomCount,
            IRoomSequenceWeightDirector director = null,
            object runState = null)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            random ??= new Random();

            var count = Mathf.Max(1, roomCount);
            var midIndexOffset = Mathf.Max(1, recipe.MidRoomCount);
            var chosen = ChooseEndlessRooms(
                recipe,
                random,
                count,
                midIndexOffset,
                director,
                runState);
            return AssembleEndlessContinuation(
                recipe,
                chosen,
                BuildSceneLookup(recipe),
                random,
                midIndexOffset);
        }

        /// <summary>
        /// Entry count for (Room, Gate)×N + Boss + Gate.
        /// </summary>
        public static int EndlessContinuationEntryCount(int roomCount)
        {
            var rooms = Mathf.Max(1, roomCount);
            return (rooms * 2) + 2;
        }

        private static List<RoomType> ChooseEndlessRooms(
            RunRoomSequenceRecipe recipe,
            Random random,
            int count,
            int midIndexOffset,
            IRoomSequenceWeightDirector director,
            object runState)
        {
            var chosen = new List<RoomType>(count);
            var baseWeights = BuildBaseWeights(recipe);
            var sequenceLength = midIndexOffset + count;

            for (var i = 0; i < count; i++)
            {
                var midIndex = midIndexOffset + i;
                var effective = CopyWeights(baseWeights);
                if (director != null)
                {
                    var context = new RoomSequenceWeightContext(
                        recipe,
                        midIndex,
                        sequenceLength,
                        chosen,
                        runState);
                    director.ModifyWeights(in context, effective);
                    ClampNonNegative(effective);
                    if (!HasPositiveWeight(effective))
                    {
                        effective = CopyWeights(baseWeights);
                    }
                }

                chosen.Add(PickMidRoomType(effective, chosen, random));
            }

            return chosen;
        }

        /// <summary>Room types offered as Crossroads destinations (room-type telegraph only).</summary>
        public static readonly RoomType[] CrossroadsDestinationTypes =
        {
            RoomType.Horde,
            RoomType.Elite,
            RoomType.Shop,
        };

        private static RoomType PickWeightedMid(
            RunRoomSequenceRecipe recipe,
            IRoomSequenceWeightDirector director,
            object runState,
            float[] baseWeights,
            List<RoomType> chosen,
            int midIndex,
            Random random)
        {
            var effective = CopyWeights(baseWeights);
            if (director != null)
            {
                var context = new RoomSequenceWeightContext(
                    recipe,
                    midIndex,
                    recipe.MidRoomCount,
                    chosen,
                    runState);
                director.ModifyWeights(in context, effective);
                ClampNonNegative(effective);
                if (!HasPositiveWeight(effective))
                {
                    effective = CopyWeights(baseWeights);
                }
            }

            return PickMidRoomType(effective, chosen, random);
        }

        /// <summary>
        /// Relief rooms (Shop, Rest, Event) may repeat, but two different relief types
        /// may not sit next to each other.
        /// </summary>
        public static bool AreAdjacentForbidden(RoomType a, RoomType b)
        {
            if (a == b)
            {
                return false;
            }

            return IsReliefRoom(a) && IsReliefRoom(b);
        }

        private static bool IsReliefRoom(RoomType type)
        {
            return type == RoomType.Shop || type == RoomType.Rest || type == RoomType.Event;
        }

        public static bool WouldBreakStreak(IReadOnlyList<RoomType> chosenSoFar, RoomType candidate)
        {
            if (chosenSoFar == null || candidate == RoomType.Crossroads)
            {
                return false;
            }

            var streak = 0;
            for (var i = chosenSoFar.Count - 1; i >= 0; i--)
            {
                var type = chosenSoFar[i];
                if (type == RoomType.Crossroads)
                {
                    continue;
                }

                if (type != candidate)
                {
                    break;
                }

                streak++;
                if (streak >= MaxConsecutiveSameType)
                {
                    return true;
                }
            }

            return false;
        }

        private static EncounterChainEntry[] AssembleChain(
            RunRoomSequenceRecipe recipe,
            IReadOnlyList<RoomType> midRooms,
            Dictionary<RoomType, string[]> sceneByType,
            Random random)
        {
            var homeScene = string.IsNullOrEmpty(recipe.HomeSceneName) ? "Hub" : recipe.HomeSceneName;
            var gateScene = string.IsNullOrEmpty(recipe.GateSceneName) ? "Gate" : recipe.GateSceneName;
            var portalGateScene = recipe.PortalGateSceneName;
            if (string.IsNullOrEmpty(portalGateScene))
            {
                portalGateScene = gateScene;
            }
            var crossroadsScene = string.IsNullOrEmpty(recipe.CrossroadsSceneName)
                ? "Crossroads"
                : recipe.CrossroadsSceneName;
            var bossScene = string.IsNullOrEmpty(recipe.BossSceneName) ? "Boss" : recipe.BossSceneName;

            // Home + (Gate, Room)×N + Gate + Boss + Gate + Home
            var entries = new EncounterChainEntry[1 + (midRooms.Count * 2) + 4];
            var write = 0;
            entries[write++] = new EncounterChainEntry(homeScene, RoomType.Home);

            for (var i = 0; i < midRooms.Count; i++)
            {
                var gateForThis = i > 0 && midRooms[i - 1] == RoomType.Crossroads
                    ? portalGateScene
                    : gateScene;
                entries[write++] = new EncounterChainEntry(gateForThis, RoomType.Gate);

                var type = midRooms[i];
                if (type == RoomType.Crossroads)
                {
                    entries[write++] = new EncounterChainEntry(crossroadsScene, RoomType.Crossroads);
                }
                else
                {
                    entries[write++] = new EncounterChainEntry(
                        PickSceneName(type, sceneByType, random, midIndex: i),
                        type);
                }
            }

            entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
            entries[write++] = new EncounterChainEntry(bossScene, RoomType.Boss);
            entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
            entries[write++] = new EncounterChainEntry(homeScene, RoomType.Home);
            return entries;
        }

        private static EncounterChainEntry[] AssembleEndlessSegment(
            RunRoomSequenceRecipe recipe,
            IReadOnlyList<RoomType> midRooms,
            Dictionary<RoomType, string[]> sceneByType,
            Random random,
            int midIndexOffset)
        {
            var gateScene = string.IsNullOrEmpty(recipe.GateSceneName) ? "Gate" : recipe.GateSceneName;
            var bossScene = string.IsNullOrEmpty(recipe.BossSceneName) ? "Boss" : recipe.BossSceneName;

            var entries = new EncounterChainEntry[EndlessSegmentEntryCount(midRooms.Count)];
            var write = 0;
            for (var i = 0; i < midRooms.Count; i++)
            {
                entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
                var type = midRooms[i];
                entries[write++] = new EncounterChainEntry(
                    PickSceneName(type, sceneByType, random, midIndex: midIndexOffset + i),
                    type);
            }

            entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
            entries[write++] = new EncounterChainEntry(bossScene, RoomType.Boss);
            entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
            return entries;
        }

        private static EncounterChainEntry[] AssembleEndlessContinuation(
            RunRoomSequenceRecipe recipe,
            IReadOnlyList<RoomType> midRooms,
            Dictionary<RoomType, string[]> sceneByType,
            Random random,
            int midIndexOffset)
        {
            var gateScene = string.IsNullOrEmpty(recipe.GateSceneName) ? "Gate" : recipe.GateSceneName;
            var bossScene = string.IsNullOrEmpty(recipe.BossSceneName) ? "Boss" : recipe.BossSceneName;

            var entries = new EncounterChainEntry[EndlessContinuationEntryCount(midRooms.Count)];
            var write = 0;
            for (var i = 0; i < midRooms.Count; i++)
            {
                var type = midRooms[i];
                entries[write++] = new EncounterChainEntry(
                    PickSceneName(type, sceneByType, random, midIndex: midIndexOffset + i),
                    type);
                entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
            }

            entries[write++] = new EncounterChainEntry(bossScene, RoomType.Boss);
            entries[write++] = new EncounterChainEntry(gateScene, RoomType.Gate);
            return entries;
        }

        /// <summary>
        /// Picks the two highest-scoring Crossroads destinations for a neutral portrait.
        /// </summary>
        public static void PickCrossroadsDestinations(
            RunRoomSequenceRecipe recipe,
            Random random,
            out RoomType first,
            out RoomType second,
            out string firstScene,
            out string secondScene)
        {
            PickCrossroadsDestinations(
                recipe,
                random,
                RoomPacingPortrait.Neutral,
                RoomPacingSettings.Default,
                out first,
                out second,
                out firstScene,
                out secondScene);
        }

        /// <summary>
        /// Picks the two highest-scoring Crossroads destinations.
        /// Ties break by recipe weight, then by enum order.
        /// </summary>
        public static void PickCrossroadsDestinations(
            RunRoomSequenceRecipe recipe,
            Random random,
            in RoomPacingPortrait portrait,
            RoomPacingSettings settings,
            out RoomType first,
            out RoomType second,
            out string firstScene,
            out string secondScene)
        {
            random ??= new Random();
            var sceneByType = BuildSceneLookup(recipe);
            RankCrossroadsDestinations(recipe, portrait, settings, out first, out second);
            firstScene = PickSceneName(first, sceneByType, random, midIndex: 1);
            secondScene = PickSceneName(second, sceneByType, random, midIndex: 1);
        }

        /// <summary>
        /// Orders Horde, Elite, and Shop by scored weight. Ties break by recipe weight, then enum order.
        /// </summary>
        public static void RankCrossroadsDestinations(
            RunRoomSequenceRecipe recipe,
            in RoomPacingPortrait portrait,
            RoomPacingSettings settings,
            out RoomType first,
            out RoomType second)
        {
            var recipeWeights = CopyBaseWeights(recipe);
            var scored = (float[])recipeWeights.Clone();
            RoomOfferUtility.Apply(scored, portrait, settings);

            var types = CrossroadsDestinationTypes;
            var order = new int[types.Length];
            for (var i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            Array.Sort(order, (a, b) => CompareCrossroadsRank(types, recipeWeights, scored, a, b));
            first = types[order[0]];
            second = types.Length > 1 ? types[order[1]] : types[order[0]];
        }

        private static int CompareCrossroadsRank(RoomType[] types, float[] recipeWeights, float[] scored, int a, int b)
        {
            var typeA = types[a];
            var typeB = types[b];
            var byScore = WeightAt(scored, typeB).CompareTo(WeightAt(scored, typeA));
            if (byScore != 0)
            {
                return byScore;
            }

            var byRecipe = WeightAt(recipeWeights, typeB).CompareTo(WeightAt(recipeWeights, typeA));
            if (byRecipe != 0)
            {
                return byRecipe;
            }

            return ((int)typeA).CompareTo((int)typeB);
        }

        private static float WeightAt(float[] weights, RoomType type)
        {
            var index = (int)type;
            if (weights == null || (uint)index >= (uint)weights.Length)
            {
                return 0f;
            }

            return weights[index];
        }

        public static float[] CopyBaseWeights(RunRoomSequenceRecipe recipe)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            return BuildBaseWeights(recipe);
        }

        /// <summary>
        /// High intensity shortens the gap between Crossroads. Zero intensity keeps the full range.
        /// </summary>
        public static int ChoosePathStretch(Random random, int minStretch, int maxStretch, float intensity)
        {
            random ??= new Random();
            minStretch = Mathf.Max(1, minStretch);
            maxStretch = Mathf.Max(minStretch, maxStretch);
            var cap = Mathf.RoundToInt(Mathf.Lerp(maxStretch, minStretch, Mathf.Clamp01(intensity)));
            cap = Mathf.Clamp(cap, minStretch, maxStretch);
            return random.Next(minStretch, cap + 1);
        }

        private static readonly RoomType[] PacedOfferTypes =
        {
            RoomType.Horde,
            RoomType.Elite,
            RoomType.Shop,
            RoomType.Rest,
            RoomType.Event,
            RoomType.Crossroads,
        };

        public static bool TrySampleMidType(float[] weights, Random random, out RoomType picked)
        {
            if (weights == null)
            {
                picked = default;
                return false;
            }

            return TryWeightedSample(weights, random ?? new Random(), out picked);
        }

        /// <summary>
        /// Samples the live retarget set, including Crossroads when it has weight.
        /// </summary>
        public static bool TrySamplePacedOffer(float[] weights, Random random, out RoomType picked)
        {
            picked = default;
            if (weights == null)
            {
                return false;
            }

            random ??= new Random();
            var total = 0f;
            for (var i = 0; i < PacedOfferTypes.Length; i++)
            {
                var weight = WeightAt(weights, PacedOfferTypes[i]);
                if (weight > 0f)
                {
                    total += weight;
                }
            }

            if (total <= 0f)
            {
                return false;
            }

            var roll = (float)(random.NextDouble() * total);
            var cursor = 0f;
            var lastPositive = PacedOfferTypes[0];
            for (var i = 0; i < PacedOfferTypes.Length; i++)
            {
                var type = PacedOfferTypes[i];
                var weight = WeightAt(weights, type);
                if (weight <= 0f)
                {
                    continue;
                }

                lastPositive = type;
                cursor += weight;
                if (roll <= cursor)
                {
                    picked = type;
                    return true;
                }
            }

            picked = lastPositive;
            return true;
        }

        public static string PickSceneNameFor(
            RunRoomSequenceRecipe recipe,
            RoomType type,
            int midIndex,
            Random random)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            return PickSceneName(type, BuildSceneLookup(recipe), random ?? new Random(), midIndex);
        }

        /// <summary>
        /// True when substituting <paramref name="candidate"/> at <paramref name="index"/>
        /// would make more than <see cref="MaxConsecutiveSameType"/> of that type in a row.
        /// Crossroads does not count toward the run.
        /// </summary>
        public static bool WouldExceedStreak(IReadOnlyList<RoomType> midRooms, int index, RoomType candidate)
        {
            if (midRooms == null || candidate == RoomType.Crossroads)
            {
                return false;
            }

            var streak = 0;
            for (var i = index - 1; i >= 0; i--)
            {
                if (midRooms[i] == RoomType.Crossroads)
                {
                    continue;
                }

                if (midRooms[i] != candidate)
                {
                    break;
                }

                streak++;
            }

            for (var i = index + 1; i < midRooms.Count; i++)
            {
                if (midRooms[i] == RoomType.Crossroads)
                {
                    continue;
                }

                if (midRooms[i] != candidate)
                {
                    break;
                }

                streak++;
            }

            return streak + 1 > MaxConsecutiveSameType;
        }

        /// <summary>
        /// Shop, Rest, and Event still never sit beside a different relief type, in either direction.
        /// </summary>
        public static bool IsReplacementLegal(IReadOnlyList<RoomType> midRooms, int index, RoomType candidate)
        {
            if (midRooms == null || index < 0 || index >= midRooms.Count)
            {
                return false;
            }

            var previous = NeighborSkippingCrossroads(midRooms, index, step: -1);
            if (previous.HasValue && AreAdjacentForbidden(previous.Value, candidate))
            {
                return false;
            }

            var following = NeighborSkippingCrossroads(midRooms, index, step: 1);
            if (following.HasValue && AreAdjacentForbidden(candidate, following.Value))
            {
                return false;
            }

            return !WouldExceedStreak(midRooms, index, candidate);
        }

        private static RoomType? NeighborSkippingCrossroads(IReadOnlyList<RoomType> midRooms, int index, int step)
        {
            for (var i = index + step; i >= 0 && i < midRooms.Count; i += step)
            {
                if (midRooms[i] != RoomType.Crossroads)
                {
                    return midRooms[i];
                }
            }

            return null;
        }

        private static RoomType PickMidRoomType(
            float[] weights,
            IReadOnlyList<RoomType> chosenSoFar,
            Random random)
        {
            var weightedTypes = CountWeightedMidTypes(weights);
            var enforceStreak = weightedTypes >= 2;

            if (TryPick(weights, chosenSoFar, random, enforceStreak, enforceAdjacency: true, out var picked))
            {
                return picked;
            }

            // Prefer keeping relief rooms apart; relax streak if the two rules deadlock
            // (e.g. only Shop+Rest weighted after three Shops).
            if (enforceStreak
                && TryPick(weights, chosenSoFar, random, enforceStreak: false, enforceAdjacency: true, out picked))
            {
                return picked;
            }

            if (TryPick(weights, chosenSoFar, random, enforceStreak: false, enforceAdjacency: false, out picked))
            {
                return picked;
            }

            return RoomType.Horde;
        }

        private static bool TryPick(
            float[] weights,
            IReadOnlyList<RoomType> chosenSoFar,
            Random random,
            bool enforceStreak,
            bool enforceAdjacency,
            out RoomType picked)
        {
            const int maxAttempts = 32;
            for (var attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (!TryWeightedSample(weights, random, out var candidate))
                {
                    break;
                }

                if (IsLegal(candidate, chosenSoFar, enforceStreak, enforceAdjacency))
                {
                    picked = candidate;
                    return true;
                }
            }

            // Deterministic scan of remaining positive-weight legal types.
            foreach (var type in MidPoolTypes)
            {
                if (weights[(int)type] <= 0f)
                {
                    continue;
                }

                if (IsLegal(type, chosenSoFar, enforceStreak, enforceAdjacency))
                {
                    picked = type;
                    return true;
                }
            }

            picked = default;
            return false;
        }

        private static bool IsLegal(
            RoomType candidate,
            IReadOnlyList<RoomType> chosenSoFar,
            bool enforceStreak,
            bool enforceAdjacency)
        {
            if (enforceAdjacency
                && chosenSoFar != null
                && chosenSoFar.Count > 0)
            {
                var previous = LastNonCrossroads(chosenSoFar);
                if (previous.HasValue && AreAdjacentForbidden(previous.Value, candidate))
                {
                    return false;
                }
            }

            if (enforceStreak && WouldBreakStreak(chosenSoFar, candidate))
            {
                return false;
            }

            return true;
        }

        private static RoomType? LastNonCrossroads(IReadOnlyList<RoomType> chosenSoFar)
        {
            for (var i = chosenSoFar.Count - 1; i >= 0; i--)
            {
                if (chosenSoFar[i] != RoomType.Crossroads)
                {
                    return chosenSoFar[i];
                }
            }

            return null;
        }

        private static bool TryWeightedSample(float[] weights, Random random, out RoomType picked)
        {
            var total = 0f;
            foreach (var type in MidPoolTypes)
            {
                var weight = weights[(int)type];
                if (weight > 0f)
                {
                    total += weight;
                }
            }

            if (total <= 0f)
            {
                picked = default;
                return false;
            }

            var roll = (float)(random.NextDouble() * total);
            var cursor = 0f;
            foreach (var type in MidPoolTypes)
            {
                var weight = weights[(int)type];
                if (weight <= 0f)
                {
                    continue;
                }

                cursor += weight;
                if (roll <= cursor)
                {
                    picked = type;
                    return true;
                }
            }

            picked = MidPoolTypes[MidPoolTypes.Length - 1];
            return true;
        }

        private static int CountWeightedMidTypes(float[] weights)
        {
            var count = 0;
            foreach (var type in MidPoolTypes)
            {
                if (weights[(int)type] > 0f)
                {
                    count++;
                }
            }

            return count;
        }

        private static float[] BuildBaseWeights(RunRoomSequenceRecipe recipe)
        {
            var weights = new float[Enum.GetValues(typeof(RoomType)).Length];
            var pools = recipe.MidRoomPools;
            if (pools == null)
            {
                return weights;
            }

            for (var i = 0; i < pools.Length; i++)
            {
                var pool = pools[i];
                if (!IsMidPoolType(pool.RoomType))
                {
                    continue;
                }

                weights[(int)pool.RoomType] = Mathf.Max(0f, pool.Weight);
            }

            return weights;
        }

        private static Dictionary<RoomType, string[]> BuildSceneLookup(RunRoomSequenceRecipe recipe)
        {
            var lookup = new Dictionary<RoomType, string[]>();
            var pools = recipe.MidRoomPools;
            if (pools == null)
            {
                return lookup;
            }

            for (var i = 0; i < pools.Length; i++)
            {
                var pool = pools[i];
                if (!IsMidPoolType(pool.RoomType))
                {
                    continue;
                }

                lookup[pool.RoomType] = pool.SceneNames ?? Array.Empty<string>();
            }

            return lookup;
        }

        private static string PickSceneName(
            RoomType type,
            Dictionary<RoomType, string[]> sceneByType,
            Random random,
            int midIndex)
        {
            if (!sceneByType.TryGetValue(type, out var scenes) || scenes == null || scenes.Length == 0)
            {
                return type.ToString();
            }

            scenes = FilterScenesForMidIndex(scenes, midIndex);
            if (type == RoomType.Horde)
            {
                scenes = FilterHordeScenesForDepth(scenes, midIndex);
            }

            if (scenes.Length == 0)
            {
                return type.ToString();
            }

            if (scenes.Length == 1)
            {
                return string.IsNullOrEmpty(scenes[0]) ? type.ToString() : scenes[0];
            }

            var index = random.Next(0, scenes.Length);
            var name = scenes[index];
            return string.IsNullOrEmpty(name) ? type.ToString() : name;
        }

        /// <summary>
        /// Teaching / tutorial scenes are first-mid only until a director owns injection.
        /// </summary>
        public static string[] FilterScenesForMidIndex(string[] scenes, int midIndex)
        {
            if (scenes == null || scenes.Length == 0)
            {
                return Array.Empty<string>();
            }

            if (midIndex <= 0)
            {
                return scenes;
            }

            var filtered = new List<string>(scenes.Length);
            for (var i = 0; i < scenes.Length; i++)
            {
                var name = scenes[i];
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                if (string.Equals(name, TeachingWaveConfig.SceneName, StringComparison.Ordinal))
                {
                    continue;
                }

                filtered.Add(name);
            }

            return filtered.Count == scenes.Length ? scenes : filtered.ToArray();
        }

        /// <summary>
        /// Horde scenes get denser as the run goes on. Names outside the band are left alone
        /// so a custom pool that does not use the Combat_0N scenes still resolves.
        /// Mid 0 prefers TeachingHorde when that scene is in the pool.
        /// </summary>
        public static string[] FilterHordeScenesForDepth(string[] scenes, int midIndex)
        {
            if (scenes == null || scenes.Length == 0)
            {
                return Array.Empty<string>();
            }

            if (midIndex <= 0)
            {
                for (var i = 0; i < scenes.Length; i++)
                {
                    if (string.Equals(scenes[i], TeachingWaveConfig.SceneName, StringComparison.Ordinal))
                    {
                        return new[] { TeachingWaveConfig.SceneName };
                    }
                }
            }

            string[] band;
            if (midIndex <= 0)
            {
                band = new[] { "Combat_01" };
            }
            else if (midIndex < 10)
            {
                band = new[] { "Combat_01", "Combat_02", "Combat_06" };
            }
            else if (midIndex < 20)
            {
                band = new[] { "Combat_02", "Combat_03", "Combat_04" };
            }
            else
            {
                band = new[] { "Combat_04", "Combat_05" };
            }

            var filtered = new List<string>(scenes.Length);
            for (var i = 0; i < scenes.Length; i++)
            {
                var name = scenes[i];
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                for (var bandIndex = 0; bandIndex < band.Length; bandIndex++)
                {
                    if (string.Equals(name, band[bandIndex], StringComparison.Ordinal))
                    {
                        filtered.Add(name);
                        break;
                    }
                }
            }

            return filtered.Count > 0 ? filtered.ToArray() : scenes;
        }

        private static bool IsMidPoolType(RoomType type)
        {
            for (var i = 0; i < MidPoolTypes.Length; i++)
            {
                if (MidPoolTypes[i] == type)
                {
                    return true;
                }
            }

            return false;
        }

        private static float[] CopyWeights(float[] source)
        {
            var copy = new float[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        private static void ClampNonNegative(float[] weights)
        {
            for (var i = 0; i < weights.Length; i++)
            {
                if (weights[i] < 0f)
                {
                    weights[i] = 0f;
                }
            }
        }

        private static bool HasPositiveWeight(float[] weights)
        {
            foreach (var type in MidPoolTypes)
            {
                if (weights[(int)type] > 0f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
