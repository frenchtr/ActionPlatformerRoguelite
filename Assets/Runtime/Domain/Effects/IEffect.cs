namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// One invocation of a scripted effect. The <see cref="EffectSituation"/> is fixed at construction.
    /// </summary>
    public interface IEffect
    {
        void Invoke();
    }
}
