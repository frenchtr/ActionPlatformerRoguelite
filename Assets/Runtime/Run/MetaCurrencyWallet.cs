using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Meta Currency Wallet")]
    public sealed class MetaCurrencyWallet : ScriptableObject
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

        public void ResetBalance()
        {
            this.balance = 0;
        }
    }
}
