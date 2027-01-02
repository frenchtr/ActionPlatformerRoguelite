namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Default <see cref="IEffect"/> base. <see cref="Invoke"/> no-ops when the host is missing.
    /// Domain effects consume <see cref="EffectPayload"/>.
    /// </summary>
    public abstract class Effect : IEffect
    {
        protected Effect(EffectPayload payload)
        {
            this.Payload = payload;
            this.Source = ResolveSource(payload);
            this.Host = EffectHosts.Resolve(payload.Subject);
        }

        protected EffectPayload Payload { get; }

        protected IEffectHost Host { get; }

        /// <summary>
        /// Source identity for modifier matching and capability casts.
        /// Prefers the payload source, then the originator identity.
        /// </summary>
        protected IEffectSource Source { get; }

        public void Invoke()
        {
            if (this.Host == null)
            {
                return;
            }

            this.InvokeEffect();
        }

        protected abstract void InvokeEffect();

        private static IEffectSource ResolveSource(EffectPayload payload)
        {
            if (payload.Source != null)
            {
                return payload.Source;
            }

            return EffectSourceIdentity.Of(payload.Originator);
        }
    }
}
