namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Who an effect happens to, and what caused it. Fixed when the effect is created.
    /// </summary>
    public readonly struct EffectSituation
    {
        public EffectSituation(IEffectHost host, object source)
            : this(host, source, EffectRank.None)
        {
        }

        public EffectSituation(IEffectHost host, object source, EffectRank rank)
        {
            this.Host = host;
            this.Source = source;
            this.Rank = rank;
        }

        /// <summary>
        /// Legacy adapter for untyped subjects until the template creation seam is removed.
        /// </summary>
        public EffectSituation(object subject, object source)
            : this(EffectHosts.ForObject(subject), source)
        {
        }

        public EffectSituation(object subject, object source, float rankValue)
            : this(EffectHosts.ForObject(subject), source, new EffectRank(rankValue))
        {
        }

        /// <summary>
        /// Who it happens to. Target resolution goes through this typed host.
        /// </summary>
        public IEffectHost Host { get; }

        /// <summary>
        /// What caused it. A condition instance, or the authored asset.
        /// </summary>
        public object Source { get; }

        /// <summary>
        /// Optional absolute Rank value for effects that scale by Rank.
        /// </summary>
        public EffectRank Rank { get; }

        public bool HasRankValue => this.Rank.HasValue;

        public float RankValue => this.Rank.Value;
    }
}
