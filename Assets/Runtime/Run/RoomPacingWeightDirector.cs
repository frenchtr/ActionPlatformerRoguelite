namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Depth curve first, then utility from rooms already placed.
    /// Vitals stay neutral here. The live portrait is applied when the next room is offered.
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
            var portrait = RoomPacingPortrait.FromPlacedRooms(context.ChosenMidRoomsSoFar);
            RoomOfferUtility.Apply(weightsByRoomType, portrait, this.Settings);
        }
    }
}
