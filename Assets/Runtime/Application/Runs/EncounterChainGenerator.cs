using System;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Owns the runtime <see cref="EncounterChainDefinition"/> produced from a recipe (+ optional director).
    /// </summary>
    public sealed class EncounterChainGenerator
    {
        private EncounterChainDefinition runtimeDefinition;
        private Random random;

        public RunRoomSequenceRecipe Recipe { get; set; }

        public IRoomSequenceWeightDirector Director { get; set; }

        public object RunState { get; set; }

        public EncounterChainDefinition RuntimeDefinition => this.runtimeDefinition;

        /// <summary>Seed actually used by the last <see cref="Regenerate"/>, including an unseeded tick count.</summary>
        public int RunSeed { get; private set; }

        public bool HasRunSeed { get; private set; }

        public EncounterChainDefinition Regenerate()
        {
            if (this.Recipe == null)
            {
                Debug.LogError("[EncounterChainGenerator] RunRoomSequenceRecipe is not assigned.");
                return this.runtimeDefinition;
            }

            var seed = this.Recipe.UseSeed ? this.Recipe.Seed : Environment.TickCount;
            this.RunSeed = seed;
            this.HasRunSeed = true;
            this.random = new Random(seed);

            var entries = EncounterChainBuilder.Build(
                this.Recipe,
                this.random,
                this.Director,
                this.RunState);

            if (this.runtimeDefinition == null)
            {
                this.runtimeDefinition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
                this.runtimeDefinition.name = "Runtime Encounter Chain";
            }

            this.runtimeDefinition.SetEntries(entries);
            Debug.Log(FormatGeneratedSummary(this.Recipe, seed, entries, this.Director != null));
            return this.runtimeDefinition;
        }

        /// <summary>
        /// Keeps entries through <paramref name="keepThroughIndex"/> and replaces the rest
        /// with one endless segment. The generator's random continues from the last build.
        /// </summary>
        public bool AppendEndlessSegment(int keepThroughIndex)
        {
            if (this.Recipe == null || this.runtimeDefinition == null)
            {
                return false;
            }

            if (keepThroughIndex < 0 || keepThroughIndex >= this.runtimeDefinition.Count)
            {
                return false;
            }

            this.random ??= new Random(this.Recipe.UseSeed ? this.Recipe.Seed : Environment.TickCount);

            var prefixEndsOnGate = this.runtimeDefinition.GetEntry(keepThroughIndex).RoomType == RoomType.Gate;
            var segment = prefixEndsOnGate
                ? EncounterChainBuilder.BuildEndlessContinuation(
                    this.Recipe,
                    this.random,
                    this.Recipe.EndlessRoomsBetweenBosses,
                    this.Director,
                    this.RunState)
                : EncounterChainBuilder.BuildEndlessSegment(
                    this.Recipe,
                    this.random,
                    this.Recipe.EndlessRoomsBetweenBosses,
                    this.Director,
                    this.RunState);

            var prefixCount = keepThroughIndex + 1;
            var combined = new EncounterChainEntry[prefixCount + segment.Length];
            for (var i = 0; i < prefixCount; i++)
            {
                combined[i] = this.runtimeDefinition.GetEntry(i);
            }

            Array.Copy(segment, 0, combined, prefixCount, segment.Length);
            this.runtimeDefinition.SetEntries(combined);
            return true;
        }

        /// <summary>
        /// Expected entry count for Home + (Gate, Room)×N + Gate + Boss + Gate + Home.
        /// </summary>
        public static int ExpectedEntryCount(int midRoomCount)
        {
            var mid = Mathf.Max(1, midRoomCount);
            return 1 + (mid * 2) + 4;
        }

        private static string FormatGeneratedSummary(
            RunRoomSequenceRecipe recipe,
            int seed,
            EncounterChainEntry[] entries,
            bool hasDirector)
        {
            var mid = new StringBuilder();
            for (var i = 0; i < entries.Length; i++)
            {
                var type = entries[i].RoomType;
                if (type is RoomType.Home or RoomType.Gate or RoomType.Boss)
                {
                    continue;
                }

                if (mid.Length > 0)
                {
                    mid.Append(" → ");
                }

                mid.Append(type).Append('(').Append(entries[i].SceneName).Append(')');
            }

            return
                $"[EncounterChainGenerator] Generated run chain entries={entries.Length} " +
                $"(expected={ExpectedEntryCount(recipe.MidRoomCount)}) midRooms={recipe.MidRoomCount} " +
                $"seed={seed} director={(hasDirector ? "yes" : "none")}: {mid}";
        }
    }
}
