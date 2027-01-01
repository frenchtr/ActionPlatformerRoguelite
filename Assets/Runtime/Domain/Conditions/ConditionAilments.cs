using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Reads live Chilled and Stunned Conditions from an entity's bank.
    /// </summary>
    public static class ConditionAilments
    {
        public const string ChilledId = "Chilled";
        public const string StunnedId = "Stunned";

        public static bool IsStunned(GameObject host)
        {
            return FindLive(host, StunnedId) != null;
        }

        /// <summary>
        /// Attack-time scale from a live Chilled Condition. 1 when none is live.
        /// A 40% slow becomes 1.4, matching the previous chill mark.
        /// </summary>
        public static float ChillTempoScale(GameObject host)
        {
            var chilled = FindLive(host, ChilledId);
            if (chilled == null)
            {
                return 1f;
            }

            var slow = SlowFraction(chilled);
            return slow > 0f ? 1f + slow : 1f;
        }

        public static float SlowFraction(ICondition chilled)
        {
            if (chilled?.Template is not ConditionTemplate template)
            {
                return 0f;
            }

            var entries = template.OnAppliedEntries;
            if (entries == null)
            {
                return 0f;
            }

            for (var i = 0; i < entries.Length; i++)
            {
                if (entries[i].Effect is SlowAttackEffectTemplate slow)
                {
                    return ConditionFactor.Resolve(slow.Amount, chilled.Magnitude, entries[i].Ratio);
                }
            }

            return 0f;
        }

        public static ICondition FindLive(GameObject host, string templateId)
        {
            var bank = FindBank(host);
            if (bank?.Conditions == null || string.IsNullOrEmpty(templateId))
            {
                return null;
            }

            var conditions = bank.Conditions;
            for (var i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                if (condition?.Template != null && condition.Template.Id == templateId)
                {
                    return condition;
                }
            }

            return null;
        }

        public static IConditionBank FindBank(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            return host.GetComponent<IConditionBank>()
                ?? host.GetComponentInParent<IConditionBank>()
                ?? host.GetComponentInChildren<IConditionBank>(true);
        }
    }
}
