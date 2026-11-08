using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Run-scoped gold balance. Distinct from hub meta currency.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Gold Wallet",
        menuName = "Action Platformer/Gold/Gold Wallet")]
    public sealed class GoldWallet : ScriptableObject, IGoldWallet
    {
        [SerializeField]
        private int balance;

        public int Balance => this.balance;

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            this.balance += amount;
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (this.balance < amount)
            {
                return false;
            }

            this.balance -= amount;
            return true;
        }

        public void ResetBalance()
        {
            this.balance = 0;
        }
    }
}
