using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// External Effects interface. Applies a list of effects to a typed host with
    /// the grant source and optional Rank.
    /// </summary>
    public interface IEffectsGrants
    {
        void Apply(
            IReadOnlyList<EffectTemplate> effects,
            IEffectHost host,
            object source,
            EffectRank rank = default);

        void Apply(IReadOnlyList<EffectTemplate> effects, EffectPayload payload);
    }
}
