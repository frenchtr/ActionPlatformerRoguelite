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
        public void Apply(IReadOnlyList<EffectTemplate> effects, EffectContext context)
        {
            if (effects == null || effects.Count == 0 || context.Subject == null)
            {
                return;
            }

            EffectTemplate.InvokeAll(effects, context);
        }
    }
}
