namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Default <see cref="IEffect"/> base. <see cref="Invoke"/> no-ops when the host is missing.
    /// Domain effects consume <see cref="EffectContext"/>.
    /// </summary>
    public abstract class Effect : IEffect
    {
        protected Effect(EffectContext context)
        {
            this.Context = context;
            this.Source = ResolveSource(context);
            this.Host = EffectHosts.Resolve(context.Subject);
        }

        protected EffectContext Context { get; }

        protected IEffectHost Host { get; }

        /// <summary>
        /// Source identity for modifier matching and capability casts.
        /// Prefers the context source, then the originator identity.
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

        private static IEffectSource ResolveSource(EffectContext context)
        {
            if (context.Source != null)
            {
                return context.Source;
            }

            return EffectSourceIdentity.Of(context.Originator);
        }
    }
}
