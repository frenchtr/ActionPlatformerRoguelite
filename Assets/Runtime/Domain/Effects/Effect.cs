namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Default <see cref="IEffect"/> base. <see cref="Invoke"/> no-ops when the host is missing.
    /// </summary>
    public abstract class Effect : IEffect
    {
        protected Effect(EffectSituation situation)
        {
            this.Situation = situation;
        }

        protected EffectSituation Situation { get; }

        public void Invoke()
        {
            if (this.Situation.Host == null)
            {
                return;
            }

            this.InvokeEffect();
        }

        protected abstract void InvokeEffect();
    }
}
