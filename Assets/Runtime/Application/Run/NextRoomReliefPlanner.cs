using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    /// <summary>
    /// Re-scores the next scheduled Horde after a room clears.
    /// An Elite, Event, Rest, Shop, Crossroads, or Boss already in that slot stays.
    /// The room after a Crossroads stays too — that slot belongs to the path slate.
    /// A Horde that still wins the score is left alone.
    /// Rest, Shop, Event, and Crossroads may replace it.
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
            in RoomPacingPortrait portrait,
            RoomPacingSettings settings,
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

            var weights = EncounterChainBuilder.CopyBaseWeights(recipe);
            RoomOfferUtility.Apply(weights, portrait, settings);
            ZeroIllegal(weights, midRooms, nextMidIndex);

            if (!EncounterChainBuilder.TrySamplePacedOffer(weights, random, out var picked))
            {
                return false;
            }

            if (picked != RoomType.Rest
                && picked != RoomType.Shop
                && picked != RoomType.Event
                && picked != RoomType.Crossroads)
            {
                return false;
            }

            replacementType = picked;
            sceneName = picked == RoomType.Crossroads
                ? CrossroadsScene(recipe)
                : EncounterChainBuilder.PickSceneNameFor(recipe, picked, nextMidIndex, random);
            return !string.IsNullOrEmpty(sceneName);
        }

        /// <summary>
        /// Maps the navigator cursor onto the next Horde and plans a replacement.
        /// </summary>
        public static bool TryPlanFromChain(
            EncounterChain chain,
            int currentChainIndex,
            in RoomPacingPortrait portrait,
            RoomPacingSettings settings,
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
            if (currentMidIndex < 0)
            {
                return false;
            }

            var nextMidIndex = currentMidIndex + 1;
            if (nextMidIndex >= midRooms.Count)
            {
                return false;
            }

            var random = new Random(MixSeed(runSeed, nextMidIndex));
            if (!TryPlan(
                    midRooms,
                    nextMidIndex,
                    portrait,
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

                if (!IsRetargetCandidate(type)
                    || !EncounterChainBuilder.IsReplacementLegal(midRooms, nextMidIndex, type))
                {
                    weights[index] = 0f;
                }
            }
        }

        private static bool IsRetargetCandidate(RoomType type)
        {
            return type == RoomType.Horde
                || type == RoomType.Rest
                || type == RoomType.Shop
                || type == RoomType.Event
                || type == RoomType.Crossroads;
        }

        private static string CrossroadsScene(RunRoomSequenceRecipe recipe)
        {
            var name = recipe != null ? recipe.CrossroadsSceneName : null;
            return string.IsNullOrEmpty(name) ? "Crossroads" : name;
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
