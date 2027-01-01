using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    /// <summary>
    /// Content entry point that builds the new effect payload, then invokes
    /// templates. Rank is still forwarded on the old situation until APR-311.
    /// </summary>
    public static class ContentEffectPayloads
    {
        public static void Apply(
            IReadOnlyList<EffectTemplate> effects,
            IRunHost host,
            IBoon boon,
            EffectRank rank = default)
        {
            if (effects == null || effects.Count == 0 || host == null)
            {
                return;
            }

            InvokeAll(effects, EffectPayloadSituations.ForBoon(host, boon), rank);
        }

        public static void InvokeAll(
            IReadOnlyList<EffectTemplate> templates,
            EffectPayload payload,
            EffectRank rank = default)
        {
            if (templates == null || templates.Count == 0)
            {
                return;
            }

            for (var i = 0; i < templates.Count; i++)
            {
                var template = templates[i];
                if (template == null)
                {
                    continue;
                }

                if (template is ContentEffectTemplate contentTemplate)
                {
                    contentTemplate.Create(payload, rank)?.Invoke();
                    continue;
                }

                template.Create(EffectPayloadSituations.ToSituation(payload, rank))?.Invoke();
            }
        }
    }
}
