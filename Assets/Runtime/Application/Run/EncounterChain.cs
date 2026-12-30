using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
{
    /// <summary>
    /// Runtime view over a serialized <see cref="EncounterChainDefinition"/>.
    /// </summary>
    public sealed class EncounterChain
    {
        private readonly EncounterChainDefinition definition;

        public EncounterChain(EncounterChainDefinition definition)
        {
            this.definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (this.definition.Count < 2)
            {
                throw new ArgumentException("Encounter chain must contain at least two entries.", nameof(definition));
            }
        }

        public int Count => this.definition.Count;

        public int StartHubIndex => 0;

        public int TrailingHubIndex => this.Count - 1;

        public string GetSceneName(int index) => this.definition.GetEntry(index).SceneName;

        public RoomType GetRoomType(int index) => this.definition.GetEntry(index).RoomType;

        public int FindLastIndex(RoomType roomType)
        {
            for (var i = this.Count - 1; i >= 0; i--)
            {
                if (this.GetRoomType(i) == roomType)
                {
                    return i;
                }
            }

            return -1;
        }

        public int FindFirstIndex(RoomType roomType)
        {
            for (var i = 0; i < this.Count; i++)
            {
                if (this.GetRoomType(i) == roomType)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
