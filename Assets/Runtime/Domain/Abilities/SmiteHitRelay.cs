using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// The next connecting Weapon hit consumes every Smite Stack and bursts only
    /// on foes that Weapon attack actually hits. Burst damage does not retrigger.
    /// </summary>
    public sealed class SmiteHitRelay : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private readonly HashSet<IHasHealth> dumped = new();
        private ISignalBus bus;
        private WeaponModule weapon;
        private SmiteInfusion infusion;
        private bool dumping;
        private bool dumpOpen;
        private float pendingBurst;
        private int pendingStacks;

        public void Bind(ISignalBus signalBus, WeaponModule weaponModule, SmiteInfusion smiteInfusion)
        {
            this.Unbind();
            this.bus = signalBus;
            this.weapon = weaponModule;
            this.infusion = smiteInfusion;
            this.bus?.Subscribe<DamagedSignal>(this.OnDamaged);
        }

        public void Unbind()
        {
            this.bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.bus = null;
            this.CloseDump();
        }

        private void OnEnable()
        {
            this.TryBindFromOwner();
        }

        private void OnDisable()
        {
            this.Unbind();
        }

        private void Update()
        {
            if (this.weapon == null || this.bus == null)
            {
                this.TryBindFromOwner();
            }

            if (!this.dumpOpen)
            {
                return;
            }

            if (this.weapon != null && this.weapon.IsAttacking)
            {
                return;
            }

            if (this.HasLiveWeaponArrow())
            {
                return;
            }

            this.CloseDump();
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (this.dumping || signal.Target?.Health == null || this.weapon == null)
            {
                return;
            }

            if (!ReferenceEquals(signal.Source, this.weapon))
            {
                return;
            }

            if (this.dumpOpen && this.pendingBurst > 0f)
            {
                this.ApplyBurst(signal.Target, this.pendingBurst, this.pendingStacks);
                return;
            }

            var owner = this.weapon.gameObject;
            var stacks = SmiteRules.CountStacks(owner);
            if (stacks <= 0)
            {
                return;
            }

            var consumed = SmiteRules.ConsumeAll(owner);
            if (consumed <= 0)
            {
                return;
            }

            this.pendingStacks = consumed;
            this.pendingBurst = SmiteRules.BurstForStacks(consumed);
            this.dumpOpen = true;
            this.infusion?.SetDumpWindowOpen(true);
            this.dumped.Clear();
            this.FindFeedback()?.PlayDumpAudio(consumed);
            this.ApplyBurst(signal.Target, this.pendingBurst, consumed);
        }

        private void ApplyBurst(IHasHealth target, float burst, int stacks)
        {
            if (target?.Health == null || burst <= 0f || !this.dumped.Add(target))
            {
                return;
            }

            this.dumping = true;
            target.Health.TakeDamage(this.weapon, burst, SmiteRules.BurstType);
            this.dumping = false;

            if (target is Component body)
            {
                this.FindFeedback()?.PlayDumpHit(body.transform.position + (Vector3.up * 1f), stacks);
            }
        }

        private void CloseDump()
        {
            this.dumpOpen = false;
            this.infusion?.SetDumpWindowOpen(false);
            this.pendingBurst = 0f;
            this.pendingStacks = 0;
            this.dumped.Clear();
        }

        private void TryBindFromOwner()
        {
            var owner = this.ResolveOwner();
            if (owner == null)
            {
                return;
            }

            var caster = owner.GetComponent<AbilityCasterModule>()
                ?? owner.GetComponentInParent<AbilityCasterModule>();
            var weaponModule = owner.GetComponent<WeaponModule>()
                ?? owner.GetComponentInParent<WeaponModule>();
            var smite = this.GetComponent<SmiteInfusion>()
                ?? owner.GetComponentInChildren<SmiteInfusion>(true);
            var bus = this.signalBus != null
                ? this.signalBus
                : caster != null ? caster.SignalBus : null;
            if (weaponModule == null || bus == null)
            {
                return;
            }

            this.Bind(bus, weaponModule, smite);
        }

        private GameObject ResolveOwner()
        {
            var caster = this.GetComponentInParent<AbilityCasterModule>();
            return caster != null ? caster.gameObject : this.transform.parent != null
                ? this.transform.parent.gameObject
                : this.gameObject;
        }

        private ISmiteFeedback FindFeedback()
        {
            return this.GetComponent<ISmiteFeedback>()
                ?? this.GetComponentInParent<ISmiteFeedback>()
                ?? this.GetComponentInChildren<ISmiteFeedback>(true);
        }

        private bool HasLiveWeaponArrow()
        {
            var arrows = FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None);
            for (var i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] != null
                    && arrows[i].isActiveAndEnabled
                    && ReferenceEquals(arrows[i].Source, this.weapon))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
