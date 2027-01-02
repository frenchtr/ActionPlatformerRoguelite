using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: the next connecting weapon hit consumes every Smite stack and
    /// deals bonus burst damage. A multi-hit swing or piercing arrow dumps once
    /// and bursts on each foe in that short window. Burst damage itself does not retrigger.
    /// </summary>
    public sealed class PrototypeSmiteHitRelay : MonoBehaviour
    {
        private ISignalBus bus;
        private WeaponModule weapon;
        private bool dumping;
        private float dumpWindowRemaining;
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
            this.dumpWindowRemaining = 0f;
            this.pendingBurst = 0f;
            this.pendingStacks = 0;
        }

        private void OnDestroy()
        {
            this.Unbind();
        }

        private void Update()
        {
            if (this.dumpWindowRemaining > 0f)
            {
                this.dumpWindowRemaining -= UnityEngine.Time.deltaTime;
            }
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

            if (this.dumpWindowRemaining > 0f && this.pendingBurst > 0f)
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
            this.dumpWindowRemaining = PrototypeSmiteRuntime.DumpWindowSeconds;
            this.ApplyBurst(signal.Target, this.pendingBurst, consumed);
        }

        private void ApplyBurst(IHasHealth target, float burst, int stacks)
        {
            if (target?.Health == null || burst <= 0f)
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
                PrototypeSmiteGlow.PlayBurst(body.transform.position + (Vector3.up * 1f), stacks);
            }
        }
    }
}
