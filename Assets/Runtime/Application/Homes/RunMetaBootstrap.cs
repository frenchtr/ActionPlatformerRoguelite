using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.VitalRegen;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Homes
{
    /// <summary>
    /// Resets run-scoped player/economy/UI state and reapplies owned meta upgrades at run start.
    /// Does not touch metaprogression currency or owned meta upgrades.
    /// On the Gameplay shell, <see cref="RunController"/> calls <see cref="ApplyForNewRun"/> when a run
    /// begins via the Hub exit Gate so purchases made in the Hub MetaShop take effect.
    /// Legacy <c>Run</c> scenes still apply once from <see cref="Start"/> when no run controller is wired.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RunMetaBootstrap : MonoBehaviour, IRunEconomy, IHomes
    {
        [SerializeField]
        private MetaProgressionService metaProgression;

        [SerializeField]
        private HealthBehaviour player;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        [SerializeField]
        private ExperienceBehaviour playerExperience;

        [SerializeField]
        private ManaBehaviour playerMana;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private RunController runController;

        [SerializeField]
        private ShopStockLedger shopStockLedger;

        [SerializeField]
        private SignatureAbilityCatalog signatureAbilityCatalog;

        private float baselineMaxHp = -1f;
        private float baselineMaxMana = -1f;

        public MetaProgressionService MetaProgression => this.metaProgression;

        public string LoadoutWeaponId =>
            this.metaProgression != null
                ? this.metaProgression.EquippedStartingWeaponId
                : string.Empty;

        public string LoadoutAbilityId => this.EquippedSignatureAbilityId;

        public int Keepsakes =>
            this.metaProgression != null && this.metaProgression.Wallet != null
                ? this.metaProgression.Wallet.Balance
                : 0;

        public bool OwnsHomeUpgrade(string upgradeId)
        {
            return this.metaProgression != null && this.metaProgression.Owns(upgradeId);
        }

        public bool IsUnlocked(RelicDefinition keepsake)
        {
            return this.metaProgression == null || this.metaProgression.IsRelicUnlocked(keepsake);
        }

        public bool TryEquipLoadoutWeapon(string weaponId)
        {
            return this.metaProgression != null && this.metaProgression.TryEquipStartingWeapon(weaponId);
        }

        public bool TryEquipLoadoutAbility(string abilityId)
        {
            if (this.metaProgression == null)
            {
                return false;
            }

            this.metaProgression.EquipSignatureAbility(abilityId);
            return true;
        }

        public IGoldWallet GoldWallet =>
            (IGoldWallet)this.goldWallet
            ?? RunGoldAccess.Wallet
            ?? this.ResolveGoldWalletBehaviour();

        public string EquippedSignatureAbilityId =>
            this.metaProgression != null
                ? this.metaProgression.EquippedSignatureAbilityId
                : SignatureAbilityIds.Default;

        private void Awake()
        {
            this.ResolveDependencies();
            this.CaptureBaselines();
            HomesAccess.Bind(this);
        }

        private void OnDestroy()
        {
            HomesAccess.Unbind(this);
        }

        private void Start()
        {
            this.ResolveDependencies();
            this.CaptureBaselines();
            this.ApplyEquippedSignatureAbility();

            // Gameplay + RunController owns apply timing at Hub exit / BeginRun.
            if (this.runController != null)
            {
                return;
            }

            this.ResetModulesThenApplyHomes();
        }

        /// <summary>
        /// Legacy scenes with no run controller still wipe modules, then apply Homes.
        /// </summary>
        public void ResetModulesThenApplyHomes()
        {
            this.ResolveDependencies();
            this.CaptureBaselines();
            this.GoldWallet?.Reset();
            this.ClearShopStock();
            this.ClearBoonBuild();
            this.playerExperience?.Experience?.Reset();
            this.ResetVitalsForNewRun();
            this.ApplyForNewRun();
        }

        /// <summary>
        /// Homes apply: Loadout and Home Upgrades. Call after Runs has reset modules.
        /// </summary>
        public void ApplyLoadoutAndUpgrades()
        {
            this.ApplyForNewRun();
        }

        /// <summary>
        /// Applies Loadout and Home Upgrades after module reset. Does not wipe Gold,
        /// Shop stock, or the Boon build.
        /// </summary>
        public void ApplyForNewRun()
        {
            this.ResolveDependencies();
            this.CaptureBaselines();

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

            this.ApplyEquippedStartingWeapon();

            this.metaProgression.CreateEffectApplicator()
                .ApplyOwnedUpgrades(wallet, this.player.Health);

            this.player.Health.Reset();
            this.playerMana?.Mana?.Reset();
            this.ApplyEquippedSignatureAbility();

            Debug.Log(
                $"[RunMetaBootstrap] Applied meta upgrades. gold={wallet.Balance} maxHp={this.player.Health.Maximum.Value}",
                this);
        }

        /// <summary>
        /// Clears HP/mana modifiers and restores captured maxima. Vitals owns this reset.
        /// </summary>
        public void ResetVitalsForNewRun()
        {
            this.ResolveDependencies();
            this.CaptureBaselines();
            if (this.player == null || this.player.Health == null)
            {
                return;
            }

            ResetRunScopedVitals(
                this.player.Health,
                this.baselineMaxHp,
                this.playerMana?.Mana,
                this.baselineMaxMana);
        }

        /// <summary>
        /// Puts the saved Ability on the live caster. Empty, unknown, or retired ids equip the default Loadout Ability.
        /// </summary>
        public void ApplyEquippedSignatureAbility()
        {
            this.ResolveDependencies();
            var requested = this.EquippedSignatureAbilityId;
            var resolved = this.signatureAbilityCatalog != null
                ? this.signatureAbilityCatalog.ResolveId(requested)
                : SignatureAbilityIds.Normalize(requested);

            if (this.metaProgression != null
                && !string.Equals(requested, resolved, System.StringComparison.Ordinal))
            {
                this.metaProgression.EquipSignatureAbility(resolved);
            }

            var caster = this.ResolveCaster();
            if (caster == null)
            {
                return;
            }

            SignatureAbilityEquipper.Equip(caster, this.signatureAbilityCatalog, resolved);
        }

        /// <summary>
        /// Puts the saved starting weapon on the live player. The hub calls this when the
        /// choice changes, and a new run calls it again.
        /// </summary>
        public void ApplyEquippedStartingWeapon()
        {
            var weapon = this.metaProgression != null
                ? this.metaProgression.EquippedStartingWeapon
                : null;
            if (weapon == null || this.player == null)
            {
                return;
            }

            var swing = this.player.GetComponent<WeaponModule>()
                ?? this.player.GetComponentInChildren<WeaponModule>(true);
            if (swing == null)
            {
                return;
            }

            if (weapon.Prefab == null)
            {
                Debug.LogWarning(
                    $"[RunMetaBootstrap] Starting weapon '{weapon.Id}' has no prefab.",
                    this);
                return;
            }

            swing.Equip(weapon);
        }

        public void ClearShopStock()
        {
            var shops = ShopsAccess.Current;
            if (shops != null)
            {
                shops.ClearStock();
                return;
            }

            new ShopsStock(this.shopStockLedger).ClearStock();
        }

        /// <summary>
        /// Clears run-scoped relics, taken unique offerings, evolutions, and offering-mutated loadouts on the player host.
        /// </summary>
        public void ClearBoonBuild()
        {
            var root = this.player != null
                ? this.player.gameObject
                : this.playerService?.Player?.Root?.gameObject;
            new BoonsClear(this.playerService).ClearBuild(BoonBuildParts.FromPlayer(root));
        }

        /// <summary>
        /// Clears HP/mana modifiers and restores maximum bases. Does not refill current
        /// (call <see cref="Health.Reset"/> / <see cref="Mana.Reset"/> after meta reapply).
        /// </summary>
        public static void ResetRunScopedVitals(
            global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health health,
            float baselineMaxHp,
            global::TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana mana,
            float baselineMaxMana)
        {
            if (health != null)
            {
                health.Current.ClearModifiers();
                health.Maximum.ClearModifiers();
                if (baselineMaxHp >= 0f)
                {
                    health.Maximum.Base = baselineMaxHp;
                }
            }

            if (mana == null)
            {
                return;
            }

            mana.Current.ClearModifiers();
            mana.Maximum.ClearModifiers();
            if (baselineMaxMana >= 0f)
            {
                mana.Maximum.Base = baselineMaxMana;
            }
        }

        /// <summary>
        /// Max health and mana captured before run offerings change them.
        /// A negative value means that vital was not captured yet.
        /// </summary>
        public bool TryGetVitalsBaselines(out float maxHp, out float maxMana)
        {
            maxHp = this.baselineMaxHp;
            maxMana = this.baselineMaxMana;
            return maxHp >= 0f || maxMana >= 0f;
        }

        private void CaptureBaselines()
        {
            if (this.baselineMaxHp < 0f && this.player != null && this.player.Health != null)
            {
                this.baselineMaxHp = this.player.Health.Maximum.Base;
            }

            if (this.baselineMaxMana < 0f && this.playerMana != null && this.playerMana.Mana != null)
            {
                this.baselineMaxMana = this.playerMana.Mana.Maximum.Base;
            }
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
                this.player = VitalsAccess.PlayerHealth(bound);
            }

            if (this.goldWallet == null)
            {
                this.goldWallet = this.ResolveGoldWalletBehaviour();
            }

            if (this.goldWallet == null && this.player != null)
            {
                this.goldWallet = this.player.GetComponent<GoldWalletBehaviour>();
            }

            if (this.playerExperience == null && this.player != null)
            {
                this.playerExperience = this.player.GetComponent<ExperienceBehaviour>()
                    ?? this.player.GetComponentInChildren<ExperienceBehaviour>(true);
            }

            if (this.playerMana == null && this.player != null)
            {
                this.playerMana = this.player.GetComponent<ManaBehaviour>()
                    ?? this.player.GetComponentInChildren<ManaBehaviour>(true);
            }
        }

        private AbilityCasterModule ResolveCaster()
        {
            if (this.player != null)
            {
                var onPlayer = this.player.GetComponent<AbilityCasterModule>()
                    ?? this.player.GetComponentInParent<AbilityCasterModule>()
                    ?? this.player.GetComponentInChildren<AbilityCasterModule>(true);
                if (onPlayer != null)
                {
                    return onPlayer;
                }
            }

            var root = this.playerService?.Player?.Root;
            if (root == null)
            {
                return null;
            }

            return root.GetComponent<AbilityCasterModule>()
                ?? root.GetComponentInChildren<AbilityCasterModule>(true);
        }

        private GoldWalletBehaviour ResolveGoldWalletBehaviour()
        {
            if (this.goldWallet != null)
            {
                return this.goldWallet;
            }

            if (RunGoldAccess.Wallet is GoldWalletBehaviour boundWallet)
            {
                return boundWallet;
            }

            if (this.player != null)
            {
                return this.player.GetComponent<GoldWalletBehaviour>()
                    ?? this.player.GetComponentInChildren<GoldWalletBehaviour>(true);
            }

            var root = this.playerService?.Player?.Root;
            if (root == null)
            {
                return null;
            }

            return root.GetComponent<GoldWalletBehaviour>()
                ?? root.GetComponentInChildren<GoldWalletBehaviour>(true);
        }
    }
}
