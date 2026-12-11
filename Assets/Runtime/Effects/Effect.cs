namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Default <see cref="IEffect"/> base. <see cref="Invoke"/> no-ops when the subject is missing.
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
            if (this.Situation.Subject == null)
            {
                return;
            }

            this.InvokeEffect();
        }

        protected abstract void InvokeEffect();
    }
}
