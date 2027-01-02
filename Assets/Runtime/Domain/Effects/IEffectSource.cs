namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Identity of what caused an effect. Boons, abilities, weapons, and
    /// conditions implement this. A GameObject uses <see cref="EffectSourceIdentity"/>.
    /// </summary>
    public interface IEffectSource
    {
    }
}
