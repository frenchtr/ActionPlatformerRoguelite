using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Owns relic fixed-damage triggers and invokes each relic's Effect.
    /// </summary>
    public sealed class FixedDamageRelicRelay : MonoBehaviour, IFixedDamageRelicRelay, IDamageSource, IHealthSpendSource
    {
        private static readonly Collider[] Nearby = new Collider[16];

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private readonly List<Registration> registrations = new();
        private readonly HashSet<IHasHealth> poisoned = new();
        private bool subscribed;
        private float sinceWeaponHit = 99f;

        public bool HasDashDamage
        {
            get
            {
                for (var i = 0; i < this.registrations.Count; i++)
                {
                    var trigger = this.registrations[i].Trigger;
                    if (trigger == FixedDamageTrigger.DashContact || trigger == FixedDamageTrigger.DashPass)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public void Register(
            FixedDamageTrigger trigger,
            EffectTemplate damageEffect,
            float radius,
            float quietSeconds,
            bool scaleByDeltaTime,
            EffectSource source)
        {
            if (damageEffect == null)
            {
                return;
            }

            this.registrations.Add(new Registration(
                trigger,
                damageEffect,
                radius > 0f ? radius : 3.5f,
                quietSeconds,
                scaleByDeltaTime,
                source));

            if (trigger == FixedDamageTrigger.DashContact || trigger == FixedDamageTrigger.DashPass)
            {
                this.GetComponent<IDashContactDamage>()?.Enable(1f);
            }
        }

        public bool TryApplyDashHit(IHasHealth target, IDamageSource dashSource)
        {
            if (target == null || !this.HasDashDamage)
            {
                return false;
            }

            var dealt = false;
            for (var i = 0; i < this.registrations.Count; i++)
            {
                var registration = this.registrations[i];
                if (registration.Trigger != FixedDamageTrigger.DashContact
                    && registration.Trigger != FixedDamageTrigger.DashPass)
                {
                    continue;
                }

                var amount = CardMagnitude(registration.DamageEffect);
                amount = BackstabDamage.Resolve(dashSource ?? this, target, amount);
                this.InvokeDamage(registration, target, amount, dashSource ?? this);
                dealt = true;
            }

            return dealt;
        }

        public void NoteWeaponHit()
        {
            this.sinceWeaponHit = 0f;
        }

        public void NoteAbilityHit(IHasHealth target)
        {
            if (target == null || !this.HasTrigger(FixedDamageTrigger.PoisonedDeathNearby))
            {
                return;
            }

            this.poisoned.Add(target);
        }

        public void Clear()
        {
            this.registrations.Clear();
            this.poisoned.Clear();
            this.sinceWeaponHit = 99f;
        }

        private void OnEnable()
        {
            this.Subscribe();
        }

        private void OnDisable()
        {
            this.Unsubscribe();
        }

        private void Update()
        {
            this.Tick(UnityEngine.Time.deltaTime);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            this.sinceWeaponHit += deltaTime;
            for (var i = 0; i < this.registrations.Count; i++)
            {
                var registration = this.registrations[i];
                if (registration.Trigger == FixedDamageTrigger.PeriodNearby)
                {
                    var amount = ScaledAmount(registration, deltaTime);
                    this.DamageNearby(registration, amount);
                }
                else if (registration.Trigger == FixedDamageTrigger.PeriodSelfSpend
                    && this.sinceWeaponHit > registration.QuietSeconds)
                {
                    var amount = ScaledAmount(registration, deltaTime);
                    this.InvokeSpend(registration, amount);
                }
            }
        }

        private void Subscribe()
        {
            if (this.subscribed || this.signalBus == null)
            {
                return;
            }

            ISignalBus bus = this.signalBus;
            bus.Subscribe<KilledSignal>(this.OnKilled);
            bus.Subscribe<RoomEnteredSignal>(this.OnRoom);
            this.subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!this.subscribed || this.signalBus == null)
            {
                return;
            }

            ISignalBus bus = this.signalBus;
            bus.Unsubscribe<KilledSignal>(this.OnKilled);
            bus.Unsubscribe<RoomEnteredSignal>(this.OnRoom);
            this.subscribed = false;
        }

        private void OnRoom(RoomEnteredSignal signal)
        {
            this.poisoned.Clear();
        }

        private void OnKilled(KilledSignal signal)
        {
            var self = this.GetComponent<IHasHealth>();
            if (signal.Target == null || ReferenceEquals(signal.Target, self) || signal.Killer == null)
            {
                return;
            }

            if (!this.IsOwnKill(signal.Killer))
            {
                return;
            }

            for (var i = 0; i < this.registrations.Count; i++)
            {
                var registration = this.registrations[i];
                if (registration.Trigger == FixedDamageTrigger.KillNearby)
                {
                    this.DamageNearby(registration, CardMagnitude(registration.DamageEffect));
                }
                else if (registration.Trigger == FixedDamageTrigger.PoisonedDeathNearby
                    && this.poisoned.Contains(signal.Target))
                {
                    this.DamageNearby(registration, CardMagnitude(registration.DamageEffect));
                }
            }
        }

        private void DamageNearby(Registration registration, float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            var count = Physics.OverlapSphereNonAlloc(
                this.transform.position,
                registration.Radius,
                Nearby,
                ~0,
                QueryTriggerInteraction.Ignore);
            var self = this.GetComponent<IHasHealth>();
            for (var i = 0; i < count; i++)
            {
                var health = Nearby[i] != null ? Nearby[i].GetComponentInParent<IHasHealth>() : null;
                if (health == null || ReferenceEquals(health, self) || health.Health == null)
                {
                    continue;
                }

                this.InvokeDamage(registration, health, amount, this);
            }
        }

        private void InvokeDamage(Registration registration, IHasHealth target, float amount, IDamageSource source)
        {
            if (target == null || amount <= 0f)
            {
                return;
            }

            var subject = target is Component component
                ? EffectHosts.ForObject(component)
                : EffectHosts.ForHealth(target.Health);
            var payload = new EffectPayload(
                subject,
                registration.Source.HasValue ? registration.Source : EffectSource.Wrap(source),
                this.gameObject);
            IEffect effect;
            if (registration.DamageEffect is DealDamageEffectTemplate deal)
            {
                effect = deal.Create(payload, amount);
            }
            else
            {
                effect = registration.DamageEffect.Create(payload);
            }

            effect?.Invoke();
        }

        private void InvokeSpend(Registration registration, float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            var payload = new EffectPayload(
                EffectHosts.ForObject(this),
                registration.Source.HasValue ? registration.Source : EffectSource.Wrap(this),
                this.gameObject);
            IEffect effect;
            if (registration.DamageEffect is SpendHealthEffectTemplate spend)
            {
                effect = new SpendHealthEffect(payload, amount);
            }
            else
            {
                effect = registration.DamageEffect.Create(payload);
            }

            effect?.Invoke();
        }

        private bool HasTrigger(FixedDamageTrigger trigger)
        {
            for (var i = 0; i < this.registrations.Count; i++)
            {
                if (this.registrations[i].Trigger == trigger)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsOwnKill(IDamageSource killer)
        {
            if (killer is not Component component)
            {
                return false;
            }

            var root = component.transform.root;
            return root == this.transform.root
                || component.transform.IsChildOf(this.transform)
                || this.transform.IsChildOf(component.transform)
                || component.gameObject == this.gameObject;
        }

        private static float CardMagnitude(EffectTemplate template)
        {
            return template is IFixedDamageCard card ? card.Magnitude : 0f;
        }

        private static float ScaledAmount(Registration registration, float deltaTime)
        {
            var amount = CardMagnitude(registration.DamageEffect);
            return registration.ScaleByDeltaTime ? amount * deltaTime : amount;
        }

        private readonly struct Registration
        {
            public Registration(
                FixedDamageTrigger trigger,
                EffectTemplate damageEffect,
                float radius,
                float quietSeconds,
                bool scaleByDeltaTime,
                EffectSource source)
            {
                this.Trigger = trigger;
                this.DamageEffect = damageEffect;
                this.Radius = radius;
                this.QuietSeconds = quietSeconds;
                this.ScaleByDeltaTime = scaleByDeltaTime;
                this.Source = source;
            }

            public FixedDamageTrigger Trigger { get; }

            public EffectTemplate DamageEffect { get; }

            public float Radius { get; }

            public float QuietSeconds { get; }

            public bool ScaleByDeltaTime { get; }

            public EffectSource Source { get; }
        }
    }
}
