namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Atomic command applied once with an <see cref="EffectContext"/>.
    /// </summary>
    public interface IEffect
    {
        void Apply(EffectContext context);
    }
}
