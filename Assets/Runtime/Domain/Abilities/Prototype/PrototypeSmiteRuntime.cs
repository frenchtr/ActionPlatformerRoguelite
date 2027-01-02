using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>PROTOTYPE shared Smite state. Not production.</summary>
    public static class PrototypeSmiteRuntime
    {
        public const float ManaPerTick = 1f;

        public const float ManaPerStack = 25f;

        public const float ChannelTickSeconds = 0.016f;

        public const float CooldownSeconds = 0.5f;

        private static readonly FieldInfo IconField =
            typeof(ConditionTemplate).GetField("icon", BindingFlags.Instance | BindingFlags.NonPublic);

        private static ConditionTemplate template;
        private static Sprite abilityIcon;
        private static Sprite buffIcon;

        public static string Phase { get; set; } = "idle";

        public static string Detail { get; set; } = "";

        public static string LastBurst { get; set; } = "none yet";

        public static int LastConsumedStacks { get; set; }

        public static float LastBurstDamage { get; set; }

        public static float ReservedMana { get; set; }

        public static string LastSfx { get; set; } = "none";

        public static string ButtonPhase { get; set; } = "idle";

        public static bool DumpWindowOpen { get; set; }

        public static string LastShakeAxis { get; set; } = "none";

        public static bool ShouldSlamShake(GameObject owner)
        {
            return DumpWindowOpen || CountStacks(owner) > 0;
        }

        public static Sprite AbilityIcon
        {
            get
            {
                if (abilityIcon == null)
                {
                    abilityIcon = LoadSprite(PrototypeSmiteIds.AbilityIconPath);
                }

                return abilityIcon;
            }
        }

        public static Sprite BuffIcon
        {
            get
            {
                if (buffIcon == null)
                {
                    buffIcon = LoadSprite(PrototypeSmiteIds.BuffIconPath);
                }

                return buffIcon;
            }
        }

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
                        maxStacks: int.MaxValue,
                        persistsUntilRemoved: true,
                        incomingMitigation: ConditionIncomingMitigation.None);
                    IconField?.SetValue(template, BuffIcon);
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

        public static IMana FindMana(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            return owner.GetComponent<IHasMana>()?.Mana
                ?? owner.GetComponentInParent<IHasMana>()?.Mana;
        }

        public static void RefundReserved(GameObject owner, IManaRestoreSource source)
        {
            var reserved = ReservedMana;
            ReservedMana = 0f;
            if (reserved <= 0f)
            {
                return;
            }

            var mana = FindMana(owner);
            if (mana == null || mana.IsFrozen)
            {
                return;
            }

            mana.Restore(source, reserved);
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

        private static Sprite LoadSprite(string path)
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
#else
            return null;
#endif
        }
    }
}
