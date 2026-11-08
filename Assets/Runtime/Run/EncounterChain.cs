using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Plain C# cursor over a linear encounter chain. Advances only after a cleared room exit.
    /// Boss clear completes the chain without an exit advance.
    /// </summary>
    public sealed class EncounterChain
    {
        private readonly EncounterChainDefinition definition;
        private bool isComplete;

        public EncounterChain(EncounterChainDefinition definition)
        {
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (this.definition.Count == 0)
            {
                throw new ArgumentException("Encounter chain must contain at least one room.", nameof(definition));
            }
        }

        public int Index { get; private set; }

        public int Count => this.definition.Count;

        public bool IsComplete => this.isComplete;

        public EncounterChainEntry Current => this.definition.GetEntry(this.Index);

        public RoomType CurrentRoomType => this.Current.RoomType;

        public EncounterChainEntry GetEntry(int index) => this.definition.GetEntry(index);

        public bool TryAdvanceAfterExit()
        {
            if (this.isComplete)
            {
                return false;
            }

            if (this.Current.RoomType == RoomType.Boss)
            {
                return false;
            }

            if (this.Index >= this.definition.Count - 1)
            {
                this.isComplete = true;
                return false;
            }

            this.Index++;
            return true;
        }

        public void CompleteFromBossClear()
        {
            if (this.Current.RoomType != RoomType.Boss)
            {
                throw new InvalidOperationException("Only a boss clear can complete the chain without an exit.");
            }

            this.isComplete = true;
        }
    }
}
