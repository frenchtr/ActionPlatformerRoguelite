using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// While the Mana Barrier relic is owned, incoming damage spends mana 1:1
    /// before health. Registers on <see cref="Health"/> in <see cref="OnEnable"/>
    /// so an earlier mitigator (block) runs first when this component follows it.
    /// </summary>
    public class ManaBarrierModule : MonoBehaviour, IManaBarrier, IIncomingDamageMitigator, IManaSpendSource
    {
        private HealthBehaviour health;
        private ManaBehaviour mana;
        private bool registeredMitigator;
        private bool isEnabled;

        public bool IsEnabled => this.isEnabled;

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>()
                ?? this.GetComponentInChildren<HealthBehaviour>(true);
            this.mana = this.GetComponent<ManaBehaviour>()
                ?? this.GetComponentInChildren<ManaBehaviour>(true);
        }

        private void OnEnable()
        {
            this.TryRegisterMitigator();
        }

        private void OnDisable()
        {
            this.UnregisterMitigator();
        }

        public void Enable()
        {
            this.isEnabled = true;
            this.TryRegisterMitigator();
        }

        public void Disable()
        {
            this.isEnabled = false;
        }

        public float MitigateIncomingDamage(IDamageSource source, float amount, IDamageType type)
        {
            if (!this.isEnabled || amount <= 0f)
            {
                return amount;
            }

            var pool = this.mana?.Mana;
            if (pool == null || pool.Current.Value <= 0f)
            {
                return amount;
            }

            var spent = Mathf.Min(amount, pool.Current.Value);
            pool.Spend(this, spent);
            return amount - spent;
        }

        private void TryRegisterMitigator()
        {
            if (this.registeredMitigator || this.health?.Health == null)
            {
                return;
            }

            this.health.Health.AddDamageMitigator(this);
            this.registeredMitigator = true;
        }

        private void UnregisterMitigator()
        {
            if (!this.registeredMitigator || this.health?.Health == null)
            {
                this.registeredMitigator = false;
                return;
            }

            this.health.Health.RemoveDamageMitigator(this);
            this.registeredMitigator = false;
        }
    }
}
