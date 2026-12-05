using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    /// <summary>
    /// Applies owned meta upgrades and resets in-run economy and offering build state at run start.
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
        /// Resets in-run gold, shop stock, offering build state, and Max HP to baseline, then reapplies owned meta upgrades.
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
            this.ClearOfferingBuild();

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

        /// <summary>
        /// Clears run-scoped relics, evolutions, and offering-mutated loadouts on the player host.
        /// </summary>
        public void ClearOfferingBuild()
        {
            var host = this.ResolveOfferingHost();
            if (host == null)
            {
                return;
            }

            ClearOfferingBuild(host);
        }

        /// <summary>
        /// Clears run-scoped offering build state on an offering host. Order: inventories, then loadouts.
        /// </summary>
        public static void ClearOfferingBuild(IOfferingHost host)
        {
            if (host == null)
            {
                return;
            }

            if (host.TryGet<IRelicInventory>(out var relics))
            {
                relics.Clear();
            }

            if (host.TryGet<IEvolutionState>(out var evolutions))
            {
                evolutions.Clear();
            }

            if (host.TryGet<IWeaponLoadout>(out var weapon))
            {
                weapon.Reset();
            }

            if (host.TryGet<IAbilityLoadout>(out var ability))
            {
                ability.Reset();
            }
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

        private IOfferingHost ResolveOfferingHost()
        {
            var bound = this.playerService?.Player?.OfferingHost;
            if (bound != null)
            {
                return bound;
            }

            if (this.player != null)
            {
                return this.player.GetComponent<OfferingHostBehaviour>()
                    ?? this.player.GetComponentInChildren<OfferingHostBehaviour>(true);
            }

            return null;
        }
    }
}
