using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// One module decides the Room clear outcome from who cleared the Room:
    /// the flat Gold purse, the clear fanfare, the exit hold, and the offering beat.
    /// </summary>
    public static class RoomClearOutcomes
    {
        /// <summary>
        /// Returns the clear outcome for the given clearer.
        /// </summary>
        public static RoomClearOutcome For(RoomClearKind kind)
        {
            switch (kind)
            {
                case RoomClearKind.CombatRoom:
                    return new RoomClearOutcome
                    {
                        Kind = RoomClearKind.CombatRoom,
                        OfferingBeat = RoomClearOfferingBeat.HordeHand,
                    };

                case RoomClearKind.Elite:
                    return new RoomClearOutcome
                    {
                        Kind = RoomClearKind.Elite,
                        SuppressClearFanfare = true,
                        HoldExit = true,
                        OfferingBeat = RoomClearOfferingBeat.EliteDraft,
                    };

                case RoomClearKind.Boss:
                    return new RoomClearOutcome
                    {
                        Kind = RoomClearKind.Boss,
                        SuppressClearFanfare = true,
                        OfferingBeat = RoomClearOfferingBeat.BossReward,
                    };

                case RoomClearKind.Event:
                    return new RoomClearOutcome
                    {
                        Kind = RoomClearKind.Event,
                        GrantsFlatGold = true,
                        OfferingBeat = RoomClearOfferingBeat.None,
                    };

                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(kind),
                        kind,
                        "Unknown Room clear kind.");
            }
        }
    }
}
