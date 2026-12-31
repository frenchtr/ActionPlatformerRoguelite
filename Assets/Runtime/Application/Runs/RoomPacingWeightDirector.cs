using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Depth curve first, then utility. Streak and repeat penalty come from rooms already
    /// placed in this build. Health, gold, and the three meters come from the live portrait on
    /// <see cref="RoomSequenceWeightContext.RunState"/> when that state is a portrait.
    /// </summary>
    public sealed class RoomPacingWeightDirector : IRoomSequenceWeightDirector
    {
        private readonly RunDepthWeightDirector depth = new RunDepthWeightDirector();

        public RoomPacingWeightDirector(RoomPacingSettings settings)
        {
            this.Settings = settings.ResolveUnset();
        }

        public RoomPacingSettings Settings { get; set; }

        public void ModifyWeights(in RoomSequenceWeightContext context, float[] weightsByRoomType)
        {
            this.depth.ModifyWeights(in context, weightsByRoomType);
            var placed = RoomPacingPortrait.FromPlacedRooms(context.ChosenMidRoomsSoFar);
            var portrait = placed;
            if (context.RunState is RoomPacingPortrait live)
            {
                portrait = new RoomPacingPortrait(
                    live.HealthFraction,
                    live.ManaFraction,
                    live.Gold,
                    live.Intensity,
                    live.Tension,
                    live.Fatigue,
                    placed.ConsecutiveFights,
                    placed.HasPenalty,
                    placed.PenalizedType,
                    live.HasLastRoom,
                    live.LastRoomType);
            }

            RoomOfferUtility.Apply(weightsByRoomType, portrait, this.Settings);
        }
    }
}
