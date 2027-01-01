namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Factory for one <see cref="IEffect"/> invocation. Does not retain the subject.
    /// </summary>
    public interface IEffectTemplate
    {
        IEffect Create(EffectSituation situation);

        IEffect Create(EffectPayload payload);
    }
}
