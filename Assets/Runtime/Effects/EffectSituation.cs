namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Who an effect happens to, and what caused it. Fixed when the effect is created.
    /// </summary>
    public readonly struct EffectSituation
    {
        public EffectSituation(object subject, object source)
        {
            this.Subject = subject;
            this.Source = source;
        }

        /// <summary>
        /// Who it happens to. A condition bank, or an offering host.
        /// </summary>
        public object Subject { get; }

        /// <summary>
        /// What caused it. A condition instance, or the authored asset.
        /// </summary>
        public object Source { get; }
    }
}
