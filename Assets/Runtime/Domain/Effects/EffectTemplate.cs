using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// ScriptableObject factory for <see cref="IEffect"/> invocations.
    /// Each <see cref="Create"/> returns a new effect; the asset is never invoked itself.
    /// </summary>
    public abstract class EffectTemplate : ScriptableObject, IEffectTemplate, IEffectSource
    {
        public abstract IEffect Create(EffectPayload payload);

        public static void InvokeAll(IReadOnlyList<EffectTemplate> templates, EffectPayload payload)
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

                template.Create(payload)?.Invoke();
            }
        }
    }
}
