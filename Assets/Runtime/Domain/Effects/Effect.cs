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
            this.SourceObject = ResolveSourceObject(payload);
            this.Host = EffectHosts.Resolve(payload.Subject);
        }

        protected EffectPayload Payload { get; }

        protected IEffectHost Host { get; }

        /// <summary>
        /// Source identity for modifier matching and typed source casts.
        /// Prefers the source marker, then the originator.
        /// </summary>
        protected object SourceObject { get; }

        public void Invoke()
        {
            if (this.Host == null)
            {
                return;
            }

            this.InvokeEffect();
        }

        protected abstract void InvokeEffect();

        private static object ResolveSourceObject(EffectPayload payload)
        {
            if (payload.Source.Value != null)
            {
                return payload.Source.Value;
            }

            return payload.Originator;
        }
    }
}
