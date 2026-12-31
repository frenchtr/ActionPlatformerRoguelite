namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Effects owner. Apply and query effects.
    /// </summary>
    public interface IEffects
    {
        void Apply(IEffect effect);
    }
}
