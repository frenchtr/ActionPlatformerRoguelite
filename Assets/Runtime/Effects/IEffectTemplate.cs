namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Factory for authored <see cref="IEffect"/> instances.
    /// </summary>
    public interface IEffectTemplate
    {
        IEffect Create();
    }
}
