namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// One invocation of a scripted effect. The <see cref="EffectContext"/> is fixed at construction.
    /// </summary>
    public interface IEffect
    {
        void Invoke();
    }
}
