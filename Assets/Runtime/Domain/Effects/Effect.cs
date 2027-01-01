namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Default <see cref="IEffect"/> base. <see cref="Invoke"/> no-ops when the host is missing.
    /// Domain effects consume <see cref="EffectPayload"/>. The old
    /// <see cref="EffectSituation"/> constructor stays so unmigrated callers compile.
    /// </summary>
    public abstract class Effect : IEffect
    {
        protected Effect(EffectPayload payload)
            : this(payload, EffectPayloadAdapter.ResolveSourceObject(payload), EffectRank.None)
        {
        }

        protected Effect(EffectSituation situation)
            : this(
                EffectPayloadAdapter.FromSituation(situation),
                situation.Source,
                situation.Rank)
        {
        }

        private Effect(EffectPayload payload, object sourceObject, EffectRank rank)
        {
            this.Payload = payload;
            this.SourceObject = sourceObject;
            this.Rank = rank;
            this.Host = EffectPayloadAdapter.ResolveHost(payload.Subject);
        }

        protected EffectPayload Payload { get; }

        protected IEffectHost Host { get; }

        /// <summary>
        /// Source identity for modifier matching and typed source casts.
        /// Prefers the source marker, then the old untyped source.
        /// </summary>
        protected object SourceObject { get; }

        /// <summary>
        /// Rank from the old grant path. Left in place until the contract step.
        /// </summary>
        protected EffectRank Rank { get; }

        public void Invoke()
        {
            if (this.Host == null)
            {
                return;
            }

            this.InvokeEffect();
        }

        protected abstract void InvokeEffect();
    }
}
