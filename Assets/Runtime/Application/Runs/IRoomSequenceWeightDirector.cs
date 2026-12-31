using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Optional hook for a future run director to bias mid-room likelihood from game state.
    /// Designer base weights are copied into <paramref name="weightsByRoomType"/> before this runs.
    /// </summary>
    public interface IRoomSequenceWeightDirector
    {
        /// <summary>
        /// Mutate effective weights in place (indexed by <c>(int)RoomType</c>). Negatives are clamped to 0 by the builder.
        /// </summary>
        void ModifyWeights(in RoomSequenceWeightContext context, float[] weightsByRoomType);
    }
}
