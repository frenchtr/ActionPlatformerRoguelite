namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss
{
    /// <summary>
    /// Decides when the boss encounter starts: the boss must be armed (room unlocked) and the
    /// player must be inside the boss room. Order does not matter; the encounter starts once.
    /// </summary>
    public sealed class BossEncounterState
    {
        private bool armed;
        private bool playerInRoom;

        public bool HasStarted { get; private set; }

        /// <summary>Returns true when this call starts the encounter.</summary>
        public bool NotifyArmed()
        {
            this.armed = true;
            return this.TryStart();
        }

        /// <summary>Returns true when this call starts the encounter.</summary>
        public bool NotifyPlayerEntered()
        {
            this.playerInRoom = true;
            return this.TryStart();
        }

        private bool TryStart()
        {
            if (this.HasStarted || !this.armed || !this.playerInRoom)
            {
                return false;
            }

            this.HasStarted = true;
            return true;
        }
    }
}
