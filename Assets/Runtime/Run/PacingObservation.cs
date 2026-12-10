using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// One pacing sample. Combat facts come from the field. The command edges are what the
    /// player did this frame, and tension reads those rather than the room's damage numbers.
    /// </summary>
    public readonly struct PacingObservation
    {
        public int SurroundingEnemies { get; init; }

        public bool HasNearest { get; init; }

        public float NearestDistance { get; init; }

        public float NearestOffsetX { get; init; }

        public float MoveX { get; init; }

        public bool DashDown { get; init; }

        public bool BackstepDown { get; init; }

        public bool AttackDown { get; init; }

        public bool BlockHeld { get; init; }

        public static PacingObservation FromSample(in IntensityFieldSample sample)
        {
            return new PacingObservation
            {
                SurroundingEnemies = sample.SurroundingEnemies,
                HasNearest = sample.HasNearest,
                NearestDistance = sample.NearestDistance,
                NearestOffsetX = sample.NearestOffsetX,
            };
        }

        public PacingObservation WithCommand(CharacterCommand command)
        {
            return new PacingObservation
            {
                SurroundingEnemies = this.SurroundingEnemies,
                HasNearest = this.HasNearest,
                NearestDistance = this.NearestDistance,
                NearestOffsetX = this.NearestOffsetX,
                MoveX = command.MoveX,
                DashDown = command.DashDown,
                BackstepDown = command.BackstepDown,
                AttackDown = command.AttackDown,
                BlockHeld = command.BlockHeld,
            };
        }
    }
}
