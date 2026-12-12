namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Who an effect happens to, and what caused it. Fixed when the effect is created.
    /// </summary>
    public readonly struct EffectSituation
    {
        public EffectSituation(object subject, object source)
            : this(subject, source, false, 0f)
        {
        }

        public EffectSituation(object subject, object source, float rankValue)
            : this(subject, source, true, rankValue)
        {
        }

        private EffectSituation(object subject, object source, bool hasRankValue, float rankValue)
        {
            this.Subject = subject;
            this.Source = source;
            this.HasRankValue = hasRankValue;
            this.RankValue = rankValue;
        }

        /// <summary>
        /// Who it happens to. A condition bank, or a run host.
        /// </summary>
        public object Subject { get; }

        /// <summary>
        /// What caused it. A condition instance, or the authored asset.
        /// </summary>
        public object Source { get; }

        public bool HasRankValue { get; }

        public float RankValue { get; }
    }
}
