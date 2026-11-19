using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    /// <summary>
    /// Owns the in-run <see cref="GoldWallet"/> / <see cref="IRunEconomy"/> and applies owned meta upgrades.
    /// On the Gameplay shell, <see cref="RunController"/> calls <see cref="ApplyForNewRun"/> when a run
    /// begins via the Hub exit Gate so purchases made in the Hub MetaShop take effect.
    /// Legacy <c>Run</c> scenes still apply once from <see cref="Start"/> when no <see cref="RunController"/> is present.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RunMetaBootstrap : MonoBehaviour, IRunEconomy
    {
        [SerializeField]
        private MetaProgressionService metaProgression;
        [SerializeField]
        private HealthBehaviour player;
        [SerializeField]
        private ShopStockLedger shopStockLedger;

        private GoldWallet goldWallet;
        private float baselineMaxHp = -1f;

        public IGoldWallet GoldWallet => this.goldWallet;

        private void Awake()
        {
            this.ResolveDependencies();
            this.goldWallet = new GoldWallet();
            this.CaptureBaselineMaxHp();
        }

        private void Start()
        {
            this.ResolveDependencies();
            this.CaptureBaselineMaxHp();

            // Gameplay + RunController owns apply timing at Hub exit / BeginRun.
            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                if (context.RunController != null)
                {
                    return;
                }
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

            this.goldWallet ??= new GoldWallet();
            this.goldWallet.Reset();
            this.ClearShopStock();

            if (this.baselineMaxHp >= 0f)
            {
                this.player.Health.Maximum.Base = this.baselineMaxHp;
            }

            this.metaProgression.CreateEffectApplicator()
                .ApplyOwnedUpgrades(this.goldWallet, this.player.Health);
            Debug.Log(
                $"[RunMetaBootstrap] Applied meta upgrades. gold={this.goldWallet.Balance} maxHp={this.player.Health.Maximum.Value}",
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
            GameplaySceneContext.TryGet(out var context);
            context?.ResolveMissingReferences();

            if (this.metaProgression == null)
            {
                this.metaProgression = context?.MetaProgression as MetaProgressionService
                    ?? ApplicationManager.Instance?.Service?.MetaProgression as MetaProgressionService;
            }

            if (this.player == null)
            {
                this.player = context?.PlayerHealth;
            }
        }
    }
}
