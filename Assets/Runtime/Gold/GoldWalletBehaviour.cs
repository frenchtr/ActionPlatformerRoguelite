using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Player-owned in-run gold. Mirrors <c>HealthBehaviour</c>: thin MB over plain <see cref="GoldWallet"/>.
    /// Binds into <see cref="ApplicationService"/> when an application service is assigned or discovered.
    /// </summary>
    public sealed class GoldWalletBehaviour : MonoBehaviour, IGoldWallet
    {
        [SerializeField]
        private ApplicationService applicationService;

        private GoldWallet wallet;

        public GoldWallet Wallet => this.EnsureWallet();

        public int Balance => this.EnsureWallet().Balance;

        private void Awake()
        {
            this.EnsureWallet();
            this.BindToApplication();
        }

        private GoldWallet EnsureWallet()
        {
            return this.wallet ??= new GoldWallet();
        }

        private void OnDestroy()
        {
            if (this.applicationService != null
                && ReferenceEquals(this.applicationService.GoldWallet, this.wallet))
            {
                this.applicationService.BindGoldWallet(null);
            }
        }

        public void Add(int amount) => this.wallet?.Add(amount);

        public bool TrySpend(int amount) => this.wallet != null && this.wallet.TrySpend(amount);

        public void Reset() => this.wallet?.Reset();

        /// <summary>
        /// Ensures the ApplicationService gold port points at this player's wallet.
        /// </summary>
        public void BindToApplication()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.applicationService != null && this.wallet != null)
            {
                this.applicationService.BindGoldWallet(this.wallet);
            }
        }
    }
}
