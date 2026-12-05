using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEngine;
using Random = System.Random;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Owns the runtime <see cref="EncounterChainDefinition"/> produced from a recipe (+ optional director).
    /// </summary>
    public sealed class EncounterChainGenerator
    {
        private EncounterChainDefinition runtimeDefinition;

        public RunRoomSequenceRecipe Recipe { get; set; }

        public IRoomSequenceWeightDirector Director { get; set; }

        public object RunState { get; set; }

        public EncounterChainDefinition RuntimeDefinition => this.runtimeDefinition;

        public EncounterChainDefinition Regenerate()
        {
            if (this.Recipe == null)
            {
                Debug.LogError("[EncounterChainGenerator] RunRoomSequenceRecipe is not assigned.");
                return this.runtimeDefinition;
            }

            var random = this.Recipe.UseSeed
                ? new Random(this.Recipe.Seed)
                : new Random();

            var entries = EncounterChainBuilder.Build(
                this.Recipe,
                random,
                this.Director,
                this.RunState);

            if (this.runtimeDefinition == null)
            {
                this.runtimeDefinition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
                this.runtimeDefinition.name = "Runtime Encounter Chain";
            }

            this.runtimeDefinition.SetEntries(entries);
            return this.runtimeDefinition;
        }
    }
}
