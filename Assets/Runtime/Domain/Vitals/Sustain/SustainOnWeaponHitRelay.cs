using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain
{
    public sealed class SustainOnWeaponHitRelay : MonoBehaviour, ISustainOnWeaponHitRelay, IHealingSource, IManaRestoreSource, IEffectSource
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private readonly List<SustainRestoreAmounts> entries = new();
        private bool isSubscribed;
        private IHasHealth hasHealth;
        private IHasMana hasMana;

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            this.ResolveVitals();
        }

        private void OnEnable()
        {
            this.Subscribe();
        }

        private void OnDisable()
        {
            this.Unsubscribe();
        }

        public void Add(float health, float mana)
        {
            if (!SustainCaps.TryFit(this.entries, ref health, ref mana))
            {
                return;
            }

            this.entries.Add(new SustainRestoreAmounts(health, mana));
        }

        public void Clear()
        {
            this.entries.Clear();
        }

        private void Subscribe()
        {
            if (this.isSubscribed || this.Bus == null)
            {
                return;
            }

            this.Bus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!this.isSubscribed || this.Bus == null)
            {
                return;
            }

            this.Bus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.isSubscribed = false;
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (this.entries.Count == 0)
            {
                return;
            }

            if (!this.IsOwnWeaponHit(signal))
            {
                return;
            }

            float healthTotal;
            float manaTotal;
            this.SumEntries(out healthTotal, out manaTotal);

            this.ResolveVitals();

            if (healthTotal != 0f && this.hasHealth?.Health != null)
            {
                this.hasHealth.Health.Heal(this, healthTotal);
            }

            if (manaTotal != 0f && this.hasMana?.Mana != null)
            {
                this.hasMana.Mana.Restore(this, manaTotal);
            }
        }

        private void SumEntries(out float health, out float mana)
        {
            health = 0f;
            mana = 0f;
            for (var i = 0; i < this.entries.Count; i++)
            {
                health += this.entries[i].Health;
                mana += this.entries[i].Mana;
            }
        }

        private void ResolveVitals()
        {
            if (this.hasHealth != null && this.hasMana != null)
            {
                return;
            }

            var behaviours = this.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var behaviour = behaviours[i];
                if (behaviour == null)
                {
                    continue;
                }

                if (this.hasHealth == null && behaviour is IHasHealth health)
                {
                    this.hasHealth = health;
                }

                if (this.hasMana == null && behaviour is IHasMana mana)
                {
                    this.hasMana = mana;
                }
            }
        }

        private bool IsOwnWeaponHit(DamagedSignal signal)
        {
            if (signal.Source is not Component sourceComponent)
            {
                return false;
            }

            var attack = sourceComponent.GetComponent<WeaponModule>()
                ?? sourceComponent.GetComponentInParent<WeaponModule>();
            if (attack == null)
            {
                return false;
            }

            if (attack.transform.root != this.transform.root)
            {
                return false;
            }

            if (signal.Target is Component targetComponent
                && targetComponent.transform.root == this.transform.root)
            {
                return false;
            }

            return true;
        }
    }
}