using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Rewards
{
    /// <summary>
    /// Distributes rewards. A conversation calls into this service; the dialog graph does not know what a reward is.
    /// The room binds its offering pool while the conversation runs. An Invoke can also name a pool, an amount, or a condition.
    /// One Invoke can call more than one of these methods. The player, the meta wallet, and the signal bus are assets.
    /// </summary>
    [CreateAssetMenu(fileName = "Reward Service", menuName = "Scriptables/Services/Reward Service")]
    public sealed class RewardService : ScriptableObject, IExperienceSource
    {
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private MetaCurrencyWallet metaCurrency;

        private CompositeOfferingPool pool;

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

            this.Grant(drawn[0]);
        }

        public void GrantGold(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            var wallet = this.ResolvePlayer()?.GoldWallet;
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

            var health = this.ResolvePlayer()?.Health;
            if (health == null || health.Health == null)
            {
                Debug.LogWarning("[Reward] No player health to damage.");
                return;
            }

            health.Health.TakeDamage(null, amount, null);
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

            bank.Apply(condition, root.gameObject);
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
                this.Grant(boon);
                return;
            }

            if (reward is HealOffering heal)
            {
                this.Grant(heal);
                return;
            }

            Debug.LogWarning("[Reward] Specific reward must be a boon or a heal offering.");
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

            this.Grant(heal);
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

            this.Grant(boon);
        }

        private void Grant(OfferingChoice choice)
        {
            if (choice == null)
            {
                return;
            }

            if (choice.IsBoon)
            {
                this.Grant(choice.Boon);
                return;
            }

            this.Grant(choice.Heal);
        }

        private void Grant(IBoon boon)
        {
            if (this.signalBus == null)
            {
                Debug.LogWarning("[Reward] No signal bus, so the boon was not granted.");
                return;
            }

            BoonGrant.ApplyAsReward(boon, this.ResolveHost(), this.signalBus, RunChoiceSource.Offering);
        }

        private void Grant(HealOffering heal)
        {
            heal?.Apply(this.ResolveHost());
        }

        private IPlayer ResolvePlayer()
        {
            return this.playerService != null ? this.playerService.Player : null;
        }

        private IRunHost ResolveHost()
        {
            var bound = this.ResolvePlayer()?.RunHost;
            if (bound != null)
            {
                return bound;
            }

            return Object.FindFirstObjectByType<RunHostBehaviour>();
        }
    }
}
