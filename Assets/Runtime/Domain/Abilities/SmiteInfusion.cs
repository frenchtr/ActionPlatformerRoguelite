using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Hold-to-channel Smite: each tick reserves mana, a Stack lands at the Stack cost,
    /// and an unfinished reservation refunds when the channel ends.
    /// </summary>
    public sealed class SmiteInfusion : MonoBehaviour, IAbilityCondition, IAbilityEffect, IAbilityEnd, IAbilityTickable, IManaRestoreSource
    {
        [SerializeField]
        private ConditionTemplate stackTemplate;

        [SerializeField]
        private float manaPerTick = SmiteRules.ManaPerTick;

        [SerializeField]
        private float manaPerStack = SmiteRules.ManaPerStack;

        private float reservedMana;
        private bool dumpWindowOpen;
        private Ability boundAbility;

        public ConditionTemplate StackTemplate
        {
            get => this.stackTemplate;
            set => this.stackTemplate = value;
        }

        public float ManaPerTick
        {
            get => this.manaPerTick;
            set => this.manaPerTick = Mathf.Max(0f, value);
        }

        public float ManaPerStack
        {
            get => this.manaPerStack;
            set => this.manaPerStack = Mathf.Max(1f, value);
        }

        public float ReservedMana => this.reservedMana;

        public bool DumpWindowOpen => this.dumpWindowOpen;

        public bool IsChanneling =>
            this.boundAbility != null && this.boundAbility.State == AbilityState.Channeling;

        public void SetDumpWindowOpen(bool open)
        {
            this.dumpWindowOpen = open;
        }

        public bool Evaluate(AbilityContext context)
        {
            var mana = ReadMana(context?.Owner);
            return mana != null && (mana.IsFrozen || mana.Current.Value >= this.manaPerTick);
        }

        public void Apply(AbilityContext context)
        {
            var owner = context?.Owner;
            var bank = SmiteRules.FindBank(owner);
            if (bank == null || owner == null || this.stackTemplate == null)
            {
                return;
            }

            this.reservedMana += this.manaPerTick;
            if (this.reservedMana + 0.001f < this.manaPerStack)
            {
                this.NotifyCharging(owner, refunded: false, interrupted: false);
                return;
            }

            this.reservedMana = 0f;
            bank.Apply(this.stackTemplate, owner, owner);
            var stacks = SmiteRules.CountStacks(owner);
            this.FindFeedback(owner)?.PlayStackLock(stacks);
            this.NotifyCharging(owner, refunded: false, interrupted: false);
        }

        public void OnEnd(AbilityContext context, bool cancelled)
        {
            var owner = context?.Owner;
            var refunded = this.reservedMana > 0.01f;
            this.RefundIfNeeded(owner);
            var interrupted = cancelled && IsOwnerDead(owner);
            this.FindFeedback(owner)?.SetCharging(
                charging: false,
                SmiteRules.CountStacks(owner),
                reservedMana: 0f,
                refunded,
                interrupted);
        }

        public void Tick(float deltaTime)
        {
            this.boundAbility ??= this.GetComponent<Ability>();
            if (this.boundAbility == null || this.boundAbility.State != AbilityState.Channeling)
            {
                return;
            }

            var owner = this.ResolveOwner();
            if (!IsOwnerDead(owner))
            {
                this.NotifyCharging(owner, refunded: false, interrupted: false);
                return;
            }

            this.boundAbility.Cancel(includeActive: true);
        }

        public void RefundIfNeeded(GameObject owner)
        {
            var reserved = this.reservedMana;
            this.reservedMana = 0f;
            if (reserved <= 0f)
            {
                return;
            }

            var mana = ReadMana(owner);
            if (mana == null || mana.IsFrozen)
            {
                return;
            }

            mana.Restore(this, reserved);
        }

        private void Awake()
        {
            this.boundAbility = this.GetComponent<Ability>();
            this.BindChannelTicks();
        }

        private void OnEnable()
        {
            this.boundAbility = this.GetComponent<Ability>();
            this.BindChannelTicks();
        }

        private void BindChannelTicks()
        {
            var ability = this.boundAbility ?? this.GetComponent<Ability>();
            var manaCost = this.GetComponent<ManaCost>();
            if (ability == null || manaCost == null)
            {
                return;
            }

            ability.BindChannelTickComponents(
                new MonoBehaviour[] { manaCost },
                new MonoBehaviour[] { manaCost });
        }

        private void NotifyCharging(GameObject owner, bool refunded, bool interrupted)
        {
            this.FindFeedback(owner)?.SetCharging(
                this.IsChanneling,
                SmiteRules.CountStacks(owner),
                this.reservedMana,
                refunded,
                interrupted);
        }

        private ISmiteFeedback FindFeedback(GameObject owner)
        {
            var local = this.GetComponent<ISmiteFeedback>();
            if (local != null)
            {
                return local;
            }

            if (owner == null)
            {
                return null;
            }

            return owner.GetComponent<ISmiteFeedback>()
                ?? owner.GetComponentInChildren<ISmiteFeedback>(true);
        }

        private GameObject ResolveOwner()
        {
            if (this.boundAbility != null)
            {
                var caster = this.boundAbility.GetComponentInParent<AbilityCasterModule>();
                if (caster != null)
                {
                    return caster.gameObject;
                }
            }

            return this.transform.parent != null ? this.transform.parent.gameObject : this.gameObject;
        }

        private static IMana ReadMana(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            var hasMana = owner.GetComponent<IHasMana>()
                ?? owner.GetComponentInParent<IHasMana>();
            return hasMana?.Mana;
        }

        private static bool IsOwnerDead(GameObject owner)
        {
            if (owner == null)
            {
                return false;
            }

            var health = owner.GetComponent<HealthBehaviour>()
                ?? owner.GetComponentInParent<HealthBehaviour>();
            return health != null && health.Health != null && health.Health.IsDead;
        }
    }
}
