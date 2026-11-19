using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Player-owned in-run gold. Mirrors <c>HealthBehaviour</c>: thin MB over plain <see cref="GoldWallet"/>.
    /// Exposed to consumers via <see cref="PlayerCharacter.IPlayer.GoldWallet"/>.
    /// </summary>
    public sealed class GoldWalletBehaviour : MonoBehaviour, IGoldWallet
    {
        private GoldWallet wallet;

        public GoldWallet Wallet => this.EnsureWallet();

        public int Balance => this.EnsureWallet().Balance;

        private void Awake()
        {
            this.EnsureWallet();
        }

        private GoldWallet EnsureWallet()
        {
            return this.wallet ??= new GoldWallet();
        }

        public void Add(int amount) => this.wallet?.Add(amount);

        public bool TrySpend(int amount) => this.wallet != null && this.wallet.TrySpend(amount);

        public void Reset() => this.wallet?.Reset();
    }
}
