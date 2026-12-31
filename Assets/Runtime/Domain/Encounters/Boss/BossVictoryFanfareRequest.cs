namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss
{
    /// <summary>
    /// Ack carried by <see cref="BossVictoryFanfareRequestedSignal"/>.
    /// The banner accepts during the synchronous publish so <see cref="BossClearFlow"/>
    /// can open the offering when no HUD is listening.
    /// </summary>
    public sealed class BossVictoryFanfareRequest
    {
        public bool Accepted { get; private set; }

        public void Accept()
        {
            this.Accepted = true;
        }
    }
}
