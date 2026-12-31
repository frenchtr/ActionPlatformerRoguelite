namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite
{
    /// <summary>
    /// Ack carried by <see cref="EliteVictoryFanfareRequestedSignal"/>.
    /// The banner accepts during the synchronous publish so <see cref="EliteClearFlow"/>
    /// can open the offering when no HUD is listening.
    /// </summary>
    public sealed class EliteVictoryFanfareRequest
    {
        public bool Accepted { get; private set; }

        public void Accept()
        {
            this.Accepted = true;
        }
    }
}
