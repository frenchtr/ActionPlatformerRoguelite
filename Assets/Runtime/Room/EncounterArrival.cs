namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Holds the wave clock until the player is inside the room.
    /// Gate unlock may arm the session first. Spawning waits for enter when the host says so.
    /// </summary>
    internal sealed class EncounterArrival
    {
        private bool waiting;
        private bool engaged;

        /// <summary>
        /// True when this arm should start the wave clock.
        /// A host that waits, and a player who is still outside, leaves the clock held.
        /// </summary>
        public bool TryEngageOnArm(bool waitForPlayer, bool playerInside)
        {
            if (this.engaged)
            {
                return false;
            }

            if (waitForPlayer && !playerInside)
            {
                this.waiting = true;
                return false;
            }

            this.engaged = true;
            this.waiting = false;
            return true;
        }

        /// <summary>
        /// True when this room enter should start a clock that arm left waiting.
        /// A second enter does not start it again.
        /// </summary>
        public bool TryEngageOnEnter()
        {
            if (this.engaged || !this.waiting)
            {
                return false;
            }

            this.engaged = true;
            this.waiting = false;
            return true;
        }
    }
}
