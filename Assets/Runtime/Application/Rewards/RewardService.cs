using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Rewards
{
    /// <summary>
    /// The only grant entry. Offerings, Shops, Events, and Dialogs request a grant.
    /// This service asks Boons, Vitals, Gold, Experience, Conditions, and Homes/Keepsakes
    /// to apply their own part. A conversation calls into this service; the dialog graph
    /// does not know what a reward is. The room binds its offering pool while the
    /// conversation runs. An Invoke can also name a pool, an amount, or a condition.
    /// One Invoke can call more than one of these methods. The player, the meta wallet,
    /// and the signal bus are assets.
    /// </summary>
    [CreateAssetMenu(fileName = "Reward Service", menuName = "Scriptables/Services/Reward Service")]
    public sealed class RewardService : ScriptableObject, IExperienceSource, IRewards
    {
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private MetaCurrencyWallet metaCurrency;

        private CompositeOfferingPool pool;

        private void OnEnable()
        {
            RewardsAccess.Bind(this);
        }

        private void OnDisable()
        {
            RewardsAccess.Unbind(this);
        }

        public void BindPool(CompositeOfferingPool pool)
        {
            this.pool = pool;
        }

        public void ClearPool(CompositeOfferingPool pool)
        {
            if (ReferenceEquals(this.pool, pool))
            {
                this.pool = null;
            }
        }

        public void GrantSustain()
        {
            this.GrantHeal();
        }

        public void GrantRelic()
        {
            this.GrantKind(BoonKind.Relic);
        }

        public void GrantAbilityUpgrade()
        {
            this.GrantKind(BoonKind.AbilityUpgrade);
        }

        public void GrantWeaponUpgrade()
        {
            this.GrantKind(BoonKind.WeaponUpgrade);
        }

        public void GrantEvolve()
        {
            this.GrantKind(BoonKind.Evolve);
        }

        public void GrantStatUpgrade()
        {
            this.GrantKind(BoonKind.StatUpgrade);
        }

        /// <summary>
        /// Draws one choice from <paramref name="pool"/> and grants it.
        /// The room's bound pool stays as it is. Put the boons and heals for this ending in the pool.
        /// </summary>
        public void GrantFromPool(CompositeOfferingPool pool)
        {
            if (pool == null)
            {
                Debug.LogWarning("[Reward] No pool to draw from.");
                return;
            }

            var drawn = pool.Draw(1, this.ResolveHost());
            if (drawn == null || drawn.Count == 0 || drawn[0] == null)
            {
                Debug.LogWarning("[Reward] No reward could be drawn.");
                return;
            }

            this.GrantChoice(drawn[0]);
        }

        public void GrantGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            var wallet = RunGoldAccess.Wallet;
            if (wallet == null)
            {
                Debug.LogWarning("[Reward] No player gold to grant.");
                return;
            }

            wallet.Add(amount);
        }

        public void GrantExperience(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            var root = this.ResolvePlayer()?.Root;
            var experience = root != null ? root.GetComponent<ExperienceBehaviour>() : null;
            if (experience == null || experience.Experience == null)
            {
                Debug.LogWarning("[Reward] No player experience to grant.");
                return;
            }

            experience.Experience.Gain(this, amount);
        }

        public void GrantMetaCurrency(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            if (this.metaCurrency == null)
            {
                Debug.LogWarning("[Reward] No meta wallet to grant.");
                return;
            }

            this.metaCurrency.Add(amount);
        }

        public void InflictDamage(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            var health = VitalsAccess.PlayerHealth(this.ResolvePlayer());
            if (health == null || health.Health == null)
            {
                Debug.LogWarning("[Reward] No player health to damage.");
                return;
            }

            health.Health.TakeDamage(null, amount, DamageTypes.Physical);
        }

        /// <summary>
        /// Applies <paramref name="condition"/> to the player.
        /// </summary>
        public void ApplyCondition(ConditionTemplate condition)
        {
            if (condition == null)
            {
                Debug.LogWarning("[Reward] No condition to apply.");
                return;
            }

            var root = this.ResolvePlayer()?.Root;
            var bank = root != null ? root.GetComponent<ConditionBank>() : null;
            if (bank == null)
            {
                Debug.LogWarning("[Reward] No player condition bank to apply.");
                return;
            }

            bank.Apply(condition, this, root.gameObject);
        }

        /// <summary>
        /// Grants this asset and skips the pool draw.
        /// </summary>
        public void Grant(ScriptableObject reward)
        {
            if (reward == null)
            {
                return;
            }

            if (reward is IBoon boon)
            {
                this.Grant(boon, this.ResolveHost(), RunChoiceSource.Offering, this.signalBus);
                return;
            }

            if (reward is HealOffering heal)
            {
                this.Grant(heal, this.ResolveHost());
                return;
            }

            Debug.LogWarning("[Reward] Specific reward must be a boon or a heal offering.");
        }

        public bool Grant(
            OfferingChoice choice,
            IRunHost host,
            RunChoiceSource source,
            ISignalBus signalBus = null)
        {
            if (choice == null)
            {
                return false;
            }

            if (choice.IsBoon)
            {
                return this.Grant(choice.Boon, host, source, signalBus);
            }

            return this.Grant(choice.Heal, host);
        }

        public bool Grant(
            IBoon boon,
            IRunHost host,
            RunChoiceSource source,
            ISignalBus signalBus = null)
        {
            var bus = signalBus ?? this.signalBus;
            if (boon == null)
            {
                return false;
            }

            if (bus == null)
            {
                Debug.LogWarning("[Reward] No signal bus, so the boon was not granted.");
                return false;
            }

            if (boon is IBoonTemplate template)
            {
                var before = BoonTemplateRules.CurrentRank(template, host);
                BoonGrant.Apply(boon, host);
                var after = BoonTemplateRules.CurrentRank(template, host);
                if (after <= before)
                {
                    return false;
                }

                bus.Publish(BoonGrantedSignals.Create(boon, host, source));
                return true;
            }

            BoonGrant.ApplyAsReward(boon, host, bus, source);
            return true;
        }

        public bool Grant(HealOffering heal, IRunHost host)
        {
            if (heal == null)
            {
                return false;
            }

            heal.Apply(host);
            return true;
        }

        private void GrantHeal()
        {
            if (this.pool == null)
            {
                Debug.LogWarning("[Reward] No pool to draw a heal.");
                return;
            }

            var heal = this.pool.DrawHeal(this.ResolveHost());
            if (heal == null)
            {
                Debug.LogWarning("[Reward] No heal offering could be drawn.");
                return;
            }

            this.Grant(heal, this.ResolveHost());
        }

        private void GrantKind(BoonKind kind)
        {
            if (this.pool == null)
            {
                Debug.LogWarning($"[Reward] No pool to draw {kind}.");
                return;
            }

            var boon = this.pool.DrawBoon(kind, this.ResolveHost());
            if (boon == null)
            {
                Debug.LogWarning($"[Reward] No {kind} boon could be drawn.");
                return;
            }

            this.Grant(boon, this.ResolveHost(), RunChoiceSource.Offering, this.signalBus);
        }

        private void GrantChoice(OfferingChoice choice)
        {
            this.Grant(choice, this.ResolveHost(), RunChoiceSource.Offering, this.signalBus);
        }

        private IPlayer ResolvePlayer()
        {
            return this.playerService != null ? this.playerService.Player : null;
        }

        private IRunHost ResolveHost()
        {
            var bound = RunHostAccess.FromPlayer(this.ResolvePlayer());
            if (bound != null)
            {
                return bound;
            }

            return Object.FindFirstObjectByType<RunHostBehaviour>();
        }
    }
}
