using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// ScriptableObject factory for <see cref="IEffect"/> invocations.
    /// Each <see cref="Create"/> returns a new effect; the asset is never invoked itself.
    /// </summary>
    public abstract class EffectTemplate : ScriptableObject, IEffectTemplate
    {
        public abstract IEffect Create(EffectSituation situation);

        public static void InvokeAll(EffectTemplate[] templates, EffectSituation situation)
        {
            if (templates == null || templates.Length == 0)
            {
                return;
            }

            for (var i = 0; i < templates.Length; i++)
            {
                var template = templates[i];
                if (template == null)
                {
                    continue;
                }

                template.Create(situation)?.Invoke();
            }
        }
    }
}
