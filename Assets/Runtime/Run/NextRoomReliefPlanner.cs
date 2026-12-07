using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Re-rolls the next scheduled Horde after the player has fought.
    /// An Elite, Event, Rest, Shop, Crossroads, or Boss already in that slot stays.
    /// The room after a Crossroads stays too — that slot belongs to the path slate.
    /// </summary>
    public static class NextRoomReliefPlanner
    {
        public static int MixSeed(int runSeed, int midIndex)
        {
            unchecked
            {
                return (runSeed * 397) ^ (midIndex * 17);
            }
        }

        public static bool TryPlan(
            IReadOnlyList<RoomType> midRooms,
            int nextMidIndex,
            int consecutiveCombatRooms,
            float healthFraction,
            HardStretchReliefSettings settings,
            RunRoomSequenceRecipe recipe,
            Random random,
            out RoomType replacementType,
            out string sceneName)
        {
            replacementType = default;
            sceneName = null;

            if (midRooms == null
                || recipe == null
                || random == null
                || nextMidIndex < 0
                || nextMidIndex >= midRooms.Count
                || midRooms[nextMidIndex] != RoomType.Horde)
            {
                return false;
            }

            if (nextMidIndex > 0 && midRooms[nextMidIndex - 1] == RoomType.Crossroads)
            {
                return false;
            }

            if (!HardStretchRelief.IsHardStretch(consecutiveCombatRooms, healthFraction, settings))
            {
                return false;
            }

            var weights = EncounterChainBuilder.CopyBaseWeights(recipe);
            HardStretchRelief.ApplyWeights(weights, consecutiveCombatRooms, healthFraction, settings);
            ZeroIllegal(weights, midRooms, nextMidIndex);

            if (!EncounterChainBuilder.TrySampleMidType(weights, random, out var picked))
            {
                return false;
            }

            if (picked != RoomType.Rest && picked != RoomType.Shop)
            {
                return false;
            }

            replacementType = picked;
            sceneName = EncounterChainBuilder.PickSceneNameFor(recipe, picked, nextMidIndex, random);
            return !string.IsNullOrEmpty(sceneName);
        }

        /// <summary>
        /// Maps the navigator cursor onto the next Horde and plans a replacement.
        /// </summary>
        public static bool TryPlanFromChain(
            EncounterChain chain,
            int currentChainIndex,
            float healthFraction,
            HardStretchReliefSettings settings,
            RunRoomSequenceRecipe recipe,
            int runSeed,
            out int chainIndex,
            out RoomType roomType,
            out string sceneName)
        {
            chainIndex = -1;
            roomType = default;
            sceneName = null;

            if (chain == null || recipe == null)
            {
                return false;
            }

            if (!TryCollectMids(chain, out var midRooms, out var chainIndices))
            {
                return false;
            }

            var currentMidIndex = IndexOf(chainIndices, currentChainIndex);
            if (currentMidIndex < 0 || !HardStretchRelief.IsCombat(midRooms[currentMidIndex]))
            {
                return false;
            }

            var nextMidIndex = currentMidIndex + 1;
            if (nextMidIndex >= midRooms.Count)
            {
                return false;
            }

            var consecutive = HardStretchRelief.CountConsecutiveCombatEndingAt(midRooms, currentMidIndex);
            var random = new Random(MixSeed(runSeed, nextMidIndex));
            if (!TryPlan(
                    midRooms,
                    nextMidIndex,
                    consecutive,
                    healthFraction,
                    settings,
                    recipe,
                    random,
                    out roomType,
                    out sceneName))
            {
                return false;
            }

            chainIndex = chainIndices[nextMidIndex];
            return true;
        }

        public static bool TryCollectMids(
            EncounterChain chain,
            out List<RoomType> midRooms,
            out List<int> chainIndices)
        {
            midRooms = new List<RoomType>();
            chainIndices = new List<int>();
            if (chain == null)
            {
                return false;
            }

            var bossIndex = chain.FindFirstIndex(RoomType.Boss);
            var limit = bossIndex >= 0 ? bossIndex : chain.Count;
            for (var i = 0; i < limit; i++)
            {
                var type = chain.GetRoomType(i);
                if (type is RoomType.Home or RoomType.Gate or RoomType.Boss)
                {
                    continue;
                }

                midRooms.Add(type);
                chainIndices.Add(i);
            }

            return midRooms.Count > 0;
        }

        private static void ZeroIllegal(float[] weights, IReadOnlyList<RoomType> midRooms, int nextMidIndex)
        {
            var types = (RoomType[])Enum.GetValues(typeof(RoomType));
            for (var i = 0; i < types.Length; i++)
            {
                var type = types[i];
                var index = (int)type;
                if ((uint)index >= (uint)weights.Length)
                {
                    continue;
                }

                if (!EncounterChainBuilder.IsReplacementLegal(midRooms, nextMidIndex, type))
                {
                    weights[index] = 0f;
                }
            }
        }

        private static int IndexOf(List<int> chainIndices, int chainIndex)
        {
            for (var i = 0; i < chainIndices.Count; i++)
            {
                if (chainIndices[i] == chainIndex)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
