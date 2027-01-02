using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Opens a short hidden Kill Credit window on the player. Any death of the
    /// watched target during that window grants the On Kill proc, regardless of
    /// which hit finished the target.
    /// </summary>
    public sealed class KillCreditWindow : MonoBehaviour, IAbilityCondition, IAbilityTickable
    {
        public const float DefaultDuration = 1f;

        [SerializeField]
        private ConditionTemplate template;

        [SerializeField]
        private float duration = DefaultDuration;

        private readonly List<Watch> watches = new();
        private ConditionTemplate runtimeTemplate;
        private ISignalBus signalBus;
        private bool subscribed;

        public ConditionTemplate Template
        {
            get => this.template;
            set => this.template = value;
        }

        public float Duration
        {
            get => this.duration;
            set => this.duration = Mathf.Max(0.01f, value);
        }

        public bool Evaluate(AbilityContext context)
        {
            return true;
        }

        public void Tick(float deltaTime)
        {
            this.ResolveWatches(Mathf.Max(0f, deltaTime));
        }

        /// <summary>
        /// Finds or adds the window on <paramref name="host"/>.
        /// </summary>
        public static KillCreditWindow Ensure(GameObject host)
        {
            if (host == null)
            {
                return null;
            }

            return host.GetComponent<KillCreditWindow>()
                ?? host.AddComponent<KillCreditWindow>();
        }

        /// <summary>
        /// Watches <paramref name="target"/> and runs <paramref name="onCredit"/> if it
        /// dies before the window ends. An already-dead target grants at once.
        /// </summary>
        public void Arm(GameObject owner, IHasHealth target, Action onCredit)
        {
            if (target == null || onCredit == null)
            {
                return;
            }

            this.BindBus(owner);
            this.ApplyCondition(owner);
            var watch = this.FindWatch(target);
            if (watch == null)
            {
                watch = new Watch
                {
                    Target = target,
                    OnCredit = onCredit,
                    Remaining = this.duration,
                };
                this.watches.Add(watch);
            }
            else
            {
                watch.OnCredit = onCredit;
                watch.Remaining = this.duration;
            }

            this.TryGrant(watch);
            this.PruneGranted();
        }

        private void OnDestroy()
        {
            this.Unsubscribe();
            if (this.runtimeTemplate != null)
            {
                Destroy(this.runtimeTemplate);
                this.runtimeTemplate = null;
            }
        }

        private void BindBus(GameObject owner)
        {
            if (this.signalBus != null)
            {
                this.Subscribe();
                return;
            }

            var caster = owner != null
                ? owner.GetComponent<AbilityCasterModule>()
                    ?? owner.GetComponentInParent<AbilityCasterModule>()
                    ?? owner.GetComponentInChildren<AbilityCasterModule>(true)
                : this.GetComponentInParent<AbilityCasterModule>();
            this.signalBus = caster != null ? caster.SignalBus : null;
            this.Subscribe();
        }

        private void ApplyCondition(GameObject owner)
        {
            var bank = this.ResolveBank(owner);
            var conditionTemplate = this.ResolveTemplate();
            if (bank == null || conditionTemplate == null)
            {
                return;
            }

            bank.Apply(conditionTemplate, owner != null ? owner : this.gameObject);
        }

        private void ResolveWatches(float deltaTime)
        {
            for (var i = this.watches.Count - 1; i >= 0; i--)
            {
                var watch = this.watches[i];
                this.TryGrant(watch);
                if (watch.Granted)
                {
                    this.watches.RemoveAt(i);
                    continue;
                }

                watch.Remaining -= deltaTime;
                if (watch.Remaining <= 0f)
                {
                    this.watches.RemoveAt(i);
                }
            }

            if (this.watches.Count == 0)
            {
                this.ClearCondition();
            }
        }

        private void TryGrant(Watch watch)
        {
            if (watch == null || watch.Granted || !IsDead(watch.Target))
            {
                return;
            }

            watch.Granted = true;
            watch.OnCredit?.Invoke();
        }

        private void PruneGranted()
        {
            for (var i = this.watches.Count - 1; i >= 0; i--)
            {
                if (this.watches[i].Granted)
                {
                    this.watches.RemoveAt(i);
                }
            }

            if (this.watches.Count == 0)
            {
                this.ClearCondition();
            }
        }

        private void OnDied(DiedSignal signal)
        {
            for (var i = 0; i < this.watches.Count; i++)
            {
                var watch = this.watches[i];
                if (watch.Granted || !IsSameTarget(watch.Target, signal.Target))
                {
                    continue;
                }

                this.TryGrant(watch);
            }

            this.PruneGranted();
        }

        private void Subscribe()
        {
            if (this.subscribed || this.signalBus == null)
            {
                return;
            }

            this.signalBus.Subscribe<DiedSignal>(this.OnDied);
            this.subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!this.subscribed || this.signalBus == null)
            {
                this.subscribed = false;
                return;
            }

            this.signalBus.Unsubscribe<DiedSignal>(this.OnDied);
            this.subscribed = false;
        }

        private IConditionBank ResolveBank(GameObject owner)
        {
            if (owner != null)
            {
                var fromOwner = owner.GetComponent<ConditionBank>()
                    ?? owner.GetComponentInParent<ConditionBank>()
                    ?? owner.GetComponentInChildren<ConditionBank>(true);
                if (fromOwner != null)
                {
                    return fromOwner;
                }
            }

            return this.GetComponentInParent<ConditionBank>()
                ?? this.GetComponentInChildren<ConditionBank>(true);
        }

        private ConditionTemplate ResolveTemplate()
        {
            if (this.template != null)
            {
                return this.template;
            }

            if (this.runtimeTemplate == null)
            {
                this.runtimeTemplate = ConditionTemplate.CreateRuntime(
                    KillCreditIds.TemplateId,
                    "Kill Credit",
                    this.duration,
                    8,
                    false,
                    ConditionIncomingMitigation.None,
                    hidden: true,
                    description: "A kill in this window refunds a charge.");
            }

            return this.runtimeTemplate;
        }

        private void ClearCondition()
        {
            var bank = this.ResolveBank(null);
            if (bank == null)
            {
                return;
            }

            var templateId = this.template != null ? this.template.Id : KillCreditIds.TemplateId;
            for (var i = bank.Conditions.Count - 1; i >= 0; i--)
            {
                var condition = bank.Conditions[i];
                if (condition != null && condition.TemplateId == templateId)
                {
                    bank.Remove(condition);
                }
            }
        }

        private Watch FindWatch(IHasHealth target)
        {
            for (var i = 0; i < this.watches.Count; i++)
            {
                var watch = this.watches[i];
                if (!watch.Granted && IsSameTarget(watch.Target, target))
                {
                    return watch;
                }
            }

            return null;
        }

        private static bool IsSameTarget(IHasHealth left, IHasHealth right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            return left?.Health != null && right?.Health != null && ReferenceEquals(left.Health, right.Health);
        }

        private static bool IsDead(IHasHealth target)
        {
            if (target == null || (target is UnityEngine.Object unityTarget && unityTarget == null))
            {
                return true;
            }

            var health = target.Health;
            if (health == null || (health is UnityEngine.Object unityHealth && unityHealth == null))
            {
                return true;
            }

            if (health is Health concrete && concrete.IsDead)
            {
                return true;
            }

            return health.Current == null || health.Current.Value <= 0f;
        }

        private sealed class Watch
        {
            public IHasHealth Target;
            public Action OnCredit;
            public float Remaining;
            public bool Granted;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.duration = Mathf.Max(0.01f, this.duration);
        }
#endif
    }
}
