using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// ScriptableObject factory for <see cref="IEffect"/> invocations.
    /// Each <see cref="Create"/> returns a new effect; the asset is never invoked itself.
    /// </summary>
    public abstract class EffectTemplate : ScriptableObject, IEffectTemplate
    {
        public abstract IEffect Create(EffectSituation situation);

        /// <summary>
        /// Default adapter so Content templates that still override the old
        /// <see cref="Create(EffectSituation)"/> path compile.
        /// </summary>
        public virtual IEffect Create(EffectPayload payload)
        {
            return this.Create(EffectPayloadAdapter.ToSituation(payload));
        }

        public static void InvokeAll(IReadOnlyList<EffectTemplate> templates, EffectSituation situation)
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

                template.Create(situation)?.Invoke();
            }
        }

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
