using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Player-owned in-run gold. Mirrors <c>HealthBehaviour</c>: thin MB over plain <see cref="GoldWallet"/>.
    /// Exposed to consumers via <see cref="PlayerCharacter.IPlayer.GoldWallet"/>.
    /// </summary>
    public sealed class GoldWalletBehaviour : MonoBehaviour, IGoldWallet, IGoldBalanceSource
    {
        private GoldWallet wallet;

        public GoldWallet Wallet => this.EnsureWallet();

        public int Balance => this.EnsureWallet().Balance;

        public event Action BalanceChanged
        {
            add => this.EnsureWallet().BalanceChanged += value;
            remove
            {
                if (this.wallet != null)
                {
                    this.wallet.BalanceChanged -= value;
                }
            }
        }

        private void Awake()
        {
            this.EnsureWallet();
        }

        private GoldWallet EnsureWallet()
        {
            return this.wallet ??= new GoldWallet();
        }

        public void Add(int amount) => this.EnsureWallet().Add(amount);

        public bool TrySpend(int amount) => this.EnsureWallet().TrySpend(amount);

        public void Reset() => this.EnsureWallet().Reset();
    }
}
