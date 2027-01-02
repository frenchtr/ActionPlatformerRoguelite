using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>PROTOTYPE shared Smite state. Not production.</summary>
    public static class PrototypeSmiteRuntime
    {
        public const int MaxCharges = 2;

        public const float RechargeSeconds = 8f;

        public const float ManaCost = 25f;

        public const int MaxStacks = 5;

        public const float DumpWindowSeconds = 0.28f;

        private static ConditionTemplate template;

        public static string Phase { get; set; } = "idle";

        public static string Detail { get; set; } = "";

        public static string LastBurst { get; set; } = "none yet";

        public static int LastConsumedStacks { get; set; }

        public static float LastBurstDamage { get; set; }

        public static ConditionTemplate Template
        {
            get
            {
                if (template == null)
                {
                    template = ConditionTemplate.CreateRuntime(
                        PrototypeSmiteIds.ConditionId,
                        PrototypeSmiteIds.ConditionName,
                        duration: 0f,
                        maxStacks: MaxStacks,
                        persistsUntilRemoved: true,
                        incomingMitigation: ConditionIncomingMitigation.None);
                }

                return template;
            }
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
            return bank != null ? bank.CountByTemplateId(PrototypeSmiteIds.ConditionId) : 0;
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
                if (condition == null || condition.TemplateId != PrototypeSmiteIds.ConditionId)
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

        public static float ReadMana(GameObject owner)
        {
            if (owner == null)
            {
                return -1f;
            }

            var mana = owner.GetComponent<IHasMana>()?.Mana
                ?? owner.GetComponentInParent<IHasMana>()?.Mana;
            return mana != null ? mana.Current.Value : -1f;
        }
    }
}
