namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Effects owner. Apply and query effects.
    /// </summary>
    public sealed class EffectsOwner : IEffects
    {
        public static readonly EffectsOwner Shared = new();

        public void Apply(IEffect effect)
        {
            effect?.Invoke();
        }
    }
}
