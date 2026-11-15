namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// In-run gold balance. Seeded by meta starting-gold upgrades; APR-21 will drop/spend against it.
    /// </summary>
    public sealed class GoldWallet : IGoldWallet
    {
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
            if (amount <= 0 || amount > this.balance)
            {
                return false;
            }

            this.balance -= amount;
            return true;
        }

        public void Reset()
        {
            this.balance = 0;
        }
    }
}
