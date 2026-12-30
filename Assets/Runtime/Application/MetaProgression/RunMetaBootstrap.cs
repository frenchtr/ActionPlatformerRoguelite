using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Content.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.IncomingDamageReduction;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Sustain;
using TravisRFrench.ActionPlatformerRoguelite.Domain.VitalRegen;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression
{
    /// <summary>
    /// Resets run-scoped player/economy/UI state and reapplies owned meta upgrades at run start.
    /// Does not touch metaprogression currency or owned meta upgrades.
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

        public IGoldWallet GoldWallet =>
            (IGoldWallet)this.goldWallet
            ?? this.playerService?.Player?.GoldWallet;

        public string EquippedSignatureAbilityId =>
            this.metaProgression != null
                ? this.metaProgression.EquippedSignatureAbilityId
                : SignatureAbilityIds.Pulse;

        private void Awake()
        {
            this.ResolveDependencies();
            this.CaptureBaselines();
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

            this.ApplyForNewRun();
        }

        /// <summary>
        /// Wipes run-scoped power, economy, XP, and offering queue, then reseeds meta StartingGold / StartingMaxHp.
        /// Safe to call every time a new run starts (including after a Hub victory loop).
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

            this.ClearBoonBuild();
            this.ApplyEquippedStartingWeapon();
            wallet.Reset();
            this.ClearShopStock();
            this.playerExperience?.Experience?.Reset();
            ResetRunScopedVitals(
                this.player.Health,
                this.baselineMaxHp,
                this.playerMana?.Mana,
                this.baselineMaxMana);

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
        /// Puts the saved signature ability on the live caster. Empty or unknown ids equip the pulse.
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
            this.shopStockLedger?.Clear();
        }

        /// <summary>
        /// Clears run-scoped relics, taken unique offerings, evolutions, and offering-mutated loadouts on the player host.
        /// </summary>
        public void ClearBoonBuild()
        {
            var host = this.ResolveRunHost();
            if (host == null)
            {
                return;
            }

            ClearBoonBuild(host);
        }

        /// <summary>
        /// Clears run-scoped offering build state on an offering host. Order: inventories
        /// (relics and taken unique offerings), conditions (so a persistent rule unregisters
        /// without counting as a dispel), dash contact, on-kill registrations, then loadouts.
        /// The ability loadout also restores a mana cost that Blood Price toggled off.
        /// </summary>
        public static void ClearBoonBuild(IRunHost host)
        {
            if (host == null)
            {
                return;
            }

            if (host.TryGet<IDraftSympathy>(out var sympathy))
            {
                sympathy.Disarm();
            }

            if (host.TryGet<IRelicInventory>(out var relics))
            {
                relics.Clear();
            }

            if (host.TryGet<IBoonRules>(out var rules))
            {
                rules.Clear();
            }

            if (host.TryGet<IBoonStacks>(out var stacks))
            {
                stacks.Clear();
            }

            if (host.TryGet<ITakenBoons>(out var takenBoons))
            {
                takenBoons.Clear();
            }

            if (host.TryGet<ITakenHeals>(out var takenHeals))
            {
                takenHeals.Clear();
            }

            if (host.TryGet<IConditionBank>(out var conditions))
            {
                conditions.Clear();
            }

            if (host.TryGet<IDashContactDamage>(out var dashContact))
            {
                dashContact.Disable();
            }

            if (host.TryGet<IConditionOnKillRelay>(out var onKill))
            {
                onKill.Clear();
            }

            if (host.TryGet<ISustainOnKillRelay>(out var sustainOnKill))
            {
                sustainOnKill.Clear();
            }

            if (host.TryGet<ISustainOnWeaponHitRelay>(out var sustainOnHit))
            {
                sustainOnHit.Clear();
            }

            if (host.TryGet<IRunRewardScalars>(out var rewardScalars))
            {
                rewardScalars.Reset();
            }

            if (host.TryGet<IVitalRegen>(out var vitalRegen))
            {
                vitalRegen.ResetTuning();
            }

            if (host.TryGet<IIncomingDamageReduction>(out var damageReduction))
            {
                damageReduction.ResetTuning();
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
                ability.SetSpendsHealthInsteadOfMana(false);
                ability.Reset();
            }

            if (host.TryGet<IHasMoveSpeed>(out var moveSpeed)
                && moveSpeed.MoveSpeed is global::TravisRFrench.ActionPlatformerRoguelite.Domain.Stats.Stat moveStat)
            {
                moveStat.ClearModifiers();
            }

            if (host.TryGet<IBlockTuning>(out var blockTuning))
            {
                blockTuning.ResetTuning();
            }

            if (host.TryGet<IParryTuning>(out var parryTuning))
            {
                parryTuning.ResetTuning();
            }

            if (host.TryGet<IDashTuning>(out var dashTuning))
            {
                dashTuning.ResetTuning();
            }

            if (host.TryGet<IJumpTuning>(out var jumpTuning))
            {
                jumpTuning.ResetTuning();
            }

            if (host.TryGet<IBackstepTuning>(out var backstepTuning))
            {
                backstepTuning.ResetTuning();
            }

            if (host.TryGet<DefenseWindowGrace>(out var grace))
            {
                grace.ResetTuning();
            }
        }

        /// <summary>
        /// Clears HP/mana modifiers and restores maximum bases. Does not refill current
        /// (call <see cref="Health.Reset"/> / <see cref="Mana.Reset"/> after meta reapply).
        /// </summary>
        public static void ResetRunScopedVitals(
            global::TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health health,
            float baselineMaxHp,
            global::TravisRFrench.ActionPlatformerRoguelite.Domain.Mana.Mana mana,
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

        private IRunHost ResolveRunHost()
        {
            var bound = this.playerService?.Player?.RunHost;
            if (bound != null)
            {
                return bound;
            }

            if (this.player != null)
            {
                return this.player.GetComponent<RunHostBehaviour>()
                    ?? this.player.GetComponentInChildren<RunHostBehaviour>(true);
            }

            return null;
        }
    }
}
