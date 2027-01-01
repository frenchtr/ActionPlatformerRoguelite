using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Applies effect lists to a typed host. Target resolution stays inside the
    /// Effects module through <see cref="IEffectHost"/> and
    /// <see cref="EffectStatResolver"/>.
    /// </summary>
    public sealed class EffectsGrants : IEffectsGrants
    {
        public void Apply(
            IReadOnlyList<EffectTemplate> effects,
            IEffectHost host,
            object source,
            EffectRank rank = default)
        {
            if (effects == null || effects.Count == 0 || host == null)
            {
                return;
            }

            EffectTemplate.InvokeAll(effects, new EffectSituation(host, source, rank));
        }

        public void Apply(IReadOnlyList<EffectTemplate> effects, EffectPayload payload)
        {
            if (effects == null || effects.Count == 0 || payload.Subject == null)
            {
                return;
            }

            EffectTemplate.InvokeAll(effects, payload);
        }
    }
}
