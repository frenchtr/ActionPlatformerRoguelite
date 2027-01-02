using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Registers Mana Strike on the player and applies it to weapon hits.
    /// </summary>
    public sealed class ManaStrikeHitRelay : MonoBehaviour, IManaStrikeHitRelay, IManaSpendSource
    {
        private float baseCost;
        private float bonus;
        private bool registered;

        public float Cost => this.registered ? Mathf.Max(0f, this.baseCost + this.bonus) : 0f;

        public bool IsRegistered => this.registered;

        public float Bonus => this.bonus;

        public void Register(float cost)
        {
            this.baseCost = Mathf.Max(0f, cost);
            this.registered = this.baseCost > 0f;
        }

        public void AddCost(float amount)
        {
            if (amount == 0f)
            {
                return;
            }

            this.bonus += amount;
        }

        public float ApplyToWeaponHit(float damage)
        {
            var cost = this.Cost;
            if (!this.registered || cost <= 0f)
            {
                return damage;
            }

            var mana = this.GetComponent<IHasMana>()?.Mana;
            if (mana == null || mana.Current.Value < cost)
            {
                return damage;
            }

            mana.Spend(this, cost);
            return damage + cost;
        }

        public void Clear()
        {
            this.baseCost = 0f;
            this.bonus = 0f;
            this.registered = false;
        }
    }
}
