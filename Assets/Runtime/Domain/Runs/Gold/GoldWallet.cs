using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    /// <summary>
    /// In-run gold balance. Runs owns the wallet; Homes seeds starting-gold upgrades after reset.
    /// Shop spend and room-clear grants resolve the same instance via <c>RunGoldAccess</c>.
    /// </summary>
    public sealed class GoldWallet : IGoldWallet, IGoldBalanceSource
    {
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

        public void Reset()
        {
            if (this.balance == 0)
            {
                return;
            }

            this.balance = 0;
            this.BalanceChanged?.Invoke();
        }
    }
}
