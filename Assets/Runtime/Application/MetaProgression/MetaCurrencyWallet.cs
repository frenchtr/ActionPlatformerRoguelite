using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Meta Currency Wallet")]
    public sealed class MetaCurrencyWallet : ScriptableObject
    {
        [SerializeField]
        private int balance;

        public int Balance => this.balance;

        public event Action BalanceChanged;

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            this.balance += amount;
            this.BalanceChanged?.Invoke();
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0 || amount > this.balance)
            {
                return false;
            }

            this.balance -= amount;
            this.BalanceChanged?.Invoke();
            return true;
        }

        public void ResetBalance()
        {
            this.balance = 0;
            this.BalanceChanged?.Invoke();
        }

        /// <summary>
        /// Sets the balance without raising <see cref="BalanceChanged"/> (used when loading a save).
        /// </summary>
        public void SetBalanceSilent(int value)
        {
            this.balance = Mathf.Max(0, value);
        }
    }
}
