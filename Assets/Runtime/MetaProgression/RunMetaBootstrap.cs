using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    /// <summary>
    /// Applies owned meta upgrades and resets in-run economy at run start.
    /// Gold lifetime lives on the player (<see cref="GoldWalletBehaviour"/>); this bootstrap only resets/applies.
    /// On the Gameplay shell, <see cref="RunController"/> calls <see cref="ApplyForNewRun"/> when a run
    /// begins via the Hub exit Gate so purchases made in the Hub MetaShop take effect.
    /// Legacy <c>Run</c> scenes still apply once from <see cref="Start"/> when no run controller is wired.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RunMetaBootstrap : MonoBehaviour, IRunEconomy
    {
        [SerializeField]
        private MetaProgressionService metaProgression;

        [SerializeField]
        private HealthBehaviour player;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private RunController runController;

        [SerializeField]
        private ShopStockLedger shopStockLedger;

        private float baselineMaxHp = -1f;

        public IGoldWallet GoldWallet =>
            (IGoldWallet)this.goldWallet
            ?? this.playerService?.Player?.GoldWallet;

        private void Awake()
        {
            this.ResolveDependencies();
            this.CaptureBaselineMaxHp();
        }

        private void Start()
        {
            this.ResolveDependencies();
            this.CaptureBaselineMaxHp();

            // Gameplay + RunController owns apply timing at Hub exit / BeginRun.
            if (this.runController != null)
            {
                return;
            }

            this.ApplyForNewRun();
        }

        /// <summary>
        /// Resets in-run gold, shop stock, and Max HP to baseline, then reapplies owned meta upgrades.
        /// Safe to call every time a new run starts (including after a Hub victory loop).
        /// </summary>
        public void ApplyForNewRun()
        {
            this.ResolveDependencies();
            this.CaptureBaselineMaxHp();

            if (this.metaProgression == null)
            {
                Debug.LogWarning("[RunMetaBootstrap] MetaProgressionService is not assigned.", this);
                return;
            }

            if (this.player == null || this.player.Health == null)
            {
                Debug.LogWarning("[RunMetaBootstrap] Player HealthBehaviour is not assigned.", this);
                return;
            }

            var wallet = this.GoldWallet;
            if (wallet == null)
            {
                Debug.LogWarning("[RunMetaBootstrap] Player GoldWallet is not bound.", this);
                return;
            }

            wallet.Reset();
            this.ClearShopStock();

            if (this.baselineMaxHp >= 0f)
            {
                this.player.Health.Maximum.Base = this.baselineMaxHp;
            }

            this.metaProgression.CreateEffectApplicator()
                .ApplyOwnedUpgrades(wallet, this.player.Health);
            Debug.Log(
                $"[RunMetaBootstrap] Applied meta upgrades. gold={wallet.Balance} maxHp={this.player.Health.Maximum.Value}",
                this);
        }

        public void ClearShopStock()
        {
            this.shopStockLedger?.Clear();
        }

        private void CaptureBaselineMaxHp()
        {
            if (this.baselineMaxHp >= 0f || this.player == null || this.player.Health == null)
            {
                return;
            }

            this.baselineMaxHp = this.player.Health.Maximum.Base;
        }

        private void ResolveDependencies()
        {
            if (this.runController == null)
            {
                this.runController = Object.FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
            }

            var bound = this.playerService?.Player;
            if (this.player == null)
            {
                this.player = bound?.Health;
            }

            if (this.goldWallet == null)
            {
                this.goldWallet = bound?.GoldWallet;
            }

            if (this.goldWallet == null && this.player != null)
            {
                this.goldWallet = this.player.GetComponent<GoldWalletBehaviour>();
            }
        }
    }
}
