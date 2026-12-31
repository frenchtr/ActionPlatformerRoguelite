using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Snapshot passed to <see cref="IRoomSequenceWeightDirector"/> for each mid-room pick.
    /// </summary>
    public readonly struct RoomSequenceWeightContext
    {
        public RoomSequenceWeightContext(
            RunRoomSequenceRecipe recipe,
            int midIndex,
            int midRoomCount,
            IReadOnlyList<RoomType> chosenMidRoomsSoFar,
            object runState)
        {
            this.Recipe = recipe;
            this.MidIndex = midIndex;
            this.MidRoomCount = midRoomCount;
            this.ChosenMidRoomsSoFar = chosenMidRoomsSoFar;
            this.RunState = runState;
        }

        public RunRoomSequenceRecipe Recipe { get; }

        public int MidIndex { get; }

        public int MidRoomCount { get; }

        public IReadOnlyList<RoomType> ChosenMidRoomsSoFar { get; }

        /// <summary>
        /// Opaque run/game state for a future director. Null until a director supplies it.
        /// </summary>
        public object RunState { get; }
    }
}
