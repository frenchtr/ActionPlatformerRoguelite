namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// One owned boon during a run. Rank is the number of times the template has been taken.
    /// </summary>
    public sealed class BoonInstance
    {
        public BoonInstance(IBoonTemplate template)
        {
            this.Template = template;
            this.Rank = 0;
        }

        public IBoonTemplate Template { get; }

        public int Rank { get; private set; }

        public bool IsAtCap
        {
            get
            {
                var cap = this.Template != null ? this.Template.RankCap : 0;
                return cap > 0 && this.Rank >= cap;
            }
        }

        public bool TryRaiseRank()
        {
            if (this.Template == null || this.IsAtCap)
            {
                return false;
            }

            this.Rank++;
            return true;
        }
    }
}
