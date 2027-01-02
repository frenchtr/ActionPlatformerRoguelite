using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Shared Smite numbers and Condition helpers. Burst stays on the prototype
    /// values until Ability Power scaling lands. Solar is the later Damage Type swap.
    /// </summary>
    public static class SmiteRules
    {
        public const float ManaPerTick = 1f;

        public const float ManaPerStack = 25f;

        public const float ChannelTickSeconds = 0.016f;

        public const float CooldownSeconds = 0.5f;

        public const float BaselineBurst = 42f;

        public const float BurstPerExtraStack = 30f;

        /// <summary>
        /// Solar when that Damage Type exists. Until then the burst stays untyped.
        /// </summary>
        public static IDamageType BurstType => null;

        public static float BurstForStacks(int stacks)
        {
            if (stacks <= 0)
            {
                return 0f;
            }

            // APR-316 owns Ability Power scaling. Keep the prototype burst readable until then.
            return BaselineBurst + (BurstPerExtraStack * (stacks - 1));
        }

        public static IConditionBank FindBank(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            return owner.GetComponent<ConditionBank>()
                ?? owner.GetComponentInParent<ConditionBank>()
                ?? owner.GetComponentInChildren<ConditionBank>(true);
        }

        public static int CountStacks(GameObject owner)
        {
            var bank = FindBank(owner);
            if (bank == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < bank.Conditions.Count; i++)
            {
                if (IsSmiteStack(bank.Conditions[i]))
                {
                    count++;
                }
            }

            return count;
        }

        public static int ConsumeAll(GameObject owner)
        {
            var bank = FindBank(owner);
            if (bank == null)
            {
                return 0;
            }

            var consumed = 0;
            for (var i = bank.Conditions.Count - 1; i >= 0; i--)
            {
                var condition = bank.Conditions[i];
                if (!IsSmiteStack(condition))
                {
                    continue;
                }

                if (bank.Remove(condition))
                {
                    consumed++;
                }
            }

            return consumed;
        }

        public static SmiteInfusion FindInfusion(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            return owner.GetComponent<SmiteInfusion>()
                ?? owner.GetComponentInParent<SmiteInfusion>()
                ?? owner.GetComponentInChildren<SmiteInfusion>(true);
        }

        public static bool IsSmiteStack(ICondition condition)
        {
            var template = condition?.Template;
            return template != null
                && (template.Id == SmiteIds.ConditionId
                    || template.DisplayName == SmiteIds.ConditionName);
        }

        public static bool ShouldSlamShake(GameObject owner)
        {
            var infusion = FindInfusion(owner);
            if (infusion != null && infusion.DumpWindowOpen)
            {
                return true;
            }

            return CountStacks(owner) > 0;
        }
    }
}
