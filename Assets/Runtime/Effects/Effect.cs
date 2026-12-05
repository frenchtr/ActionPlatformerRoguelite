namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Default <see cref="IEffect"/> base with shared null-guards.
    /// </summary>
    public abstract class Effect : IEffect
    {
        public void Apply(EffectContext context)
        {
            if (context.Target == null)
            {
                return;
            }

            this.ApplyEffect(context);
        }

        protected abstract void ApplyEffect(EffectContext context);
    }
}
