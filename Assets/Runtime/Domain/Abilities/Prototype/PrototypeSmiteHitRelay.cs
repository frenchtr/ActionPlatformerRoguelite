using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: the next connecting weapon hit consumes every Smite stack and
    /// deals bonus burst damage only to foes that weapon attack actually hits.
    /// Burst damage itself does not retrigger.
    /// </summary>
    public sealed class PrototypeSmiteHitRelay : MonoBehaviour
    {
        private readonly HashSet<IHasHealth> dumped = new();
        private ISignalBus bus;
        private WeaponModule weapon;
        private bool dumping;
        private bool dumpOpen;
        private float pendingBurst;
        private int pendingStacks;

        public void Bind(ISignalBus signalBus, WeaponModule weaponModule)
        {
            this.Unbind();
            this.bus = signalBus;
            this.weapon = weaponModule;
            this.bus?.Subscribe<DamagedSignal>(this.OnDamaged);
        }

        public void Unbind()
        {
            this.bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.bus = null;
            this.CloseDump();
        }

        private void OnDestroy()
        {
            this.Unbind();
        }

        private void Update()
        {
            if (!this.dumpOpen)
            {
                return;
            }

            if (this.weapon != null && this.weapon.IsAttacking)
            {
                return;
            }

            if (HasLiveWeaponArrow(this.weapon))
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
            var stacks = PrototypeSmiteRuntime.CountStacks(owner);
            if (stacks <= 0)
            {
                return;
            }

            var consumed = PrototypeSmiteRuntime.ConsumeAll(owner);
            if (consumed <= 0)
            {
                return;
            }

            this.pendingStacks = consumed;
            this.pendingBurst = PrototypeSmiteDamage.BurstForStacks(consumed);
            this.dumpOpen = true;
            PrototypeSmiteRuntime.DumpWindowOpen = true;
            this.dumped.Clear();
            PrototypeSmiteAudio.PlayHit(consumed);
            this.ApplyBurst(signal.Target, this.pendingBurst, consumed);
        }

        private void ApplyBurst(IHasHealth target, float burst, int stacks)
        {
            if (target?.Health == null || burst <= 0f || !this.dumped.Add(target))
            {
                return;
            }

            this.dumping = true;
            target.Health.TakeDamage(this.weapon, burst, PrototypeSmiteDamage.BurstType);
            this.dumping = false;

            PrototypeSmiteRuntime.LastConsumedStacks = stacks;
            PrototypeSmiteRuntime.LastBurstDamage = burst;
            PrototypeSmiteRuntime.LastBurst =
                $"consumed {stacks} stack{(stacks == 1 ? "" : "s")}  burst {burst:0}  type {(PrototypeSmiteDamage.BurstType == null ? "untyped" : "typed")}";
            PrototypeSmiteRuntime.Phase = "dumped";
            PrototypeSmiteRuntime.Detail = PrototypeSmiteRuntime.LastBurst;

            if (target is Component body)
            {
                PrototypeSmiteGlow.PlayHitSpark(body.transform.position + (Vector3.up * 1f), stacks);
            }
        }

        private void CloseDump()
        {
            this.dumpOpen = false;
            PrototypeSmiteRuntime.DumpWindowOpen = false;
            this.pendingBurst = 0f;
            this.pendingStacks = 0;
            this.dumped.Clear();
        }

        private static bool HasLiveWeaponArrow(WeaponModule weapon)
        {
            if (weapon == null)
            {
                return false;
            }

            var arrows = FindObjectsByType<ArrowProjectile>(FindObjectsSortMode.None);
            for (var i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] != null && arrows[i].isActiveAndEnabled)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
