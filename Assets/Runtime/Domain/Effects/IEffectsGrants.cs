using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// External Effects interface. Applies a list of effects with the new payload.
    /// </summary>
    public interface IEffectsGrants
    {
        void Apply(IReadOnlyList<EffectTemplate> effects, EffectPayload payload);
    }
}
