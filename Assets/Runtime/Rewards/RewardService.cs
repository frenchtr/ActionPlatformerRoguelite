using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rewards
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
            this.GrantKind(OfferingKind.Sustain);
        }

        public void GrantRelic()
        {
            this.GrantKind(OfferingKind.Relic);
        }

        public void GrantAbilityUpgrade()
        {
            this.GrantKind(OfferingKind.AbilityUpgrade);
        }

        public void GrantWeaponUpgrade()
        {
            this.GrantKind(OfferingKind.WeaponUpgrade);
        }

        public void GrantEvolve()
        {
            this.GrantKind(OfferingKind.Evolve);
        }

        public void GrantStatUpgrade()
        {
            this.GrantKind(OfferingKind.StatUpgrade);
        }

        /// <summary>
        /// Draws one offering from <paramref name="pool"/> and grants it.
        /// The room's bound pool stays as it is. Put the offerings for this ending in the pool.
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
                Debug.LogWarning("[Reward] No offering could be drawn.");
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
        public void Grant(ScriptableObject offering)
        {
            if (offering == null)
            {
                return;
            }

            if (offering is not IOffering reward)
            {
                Debug.LogWarning("[Reward] Specific offering must be an offering asset.");
                return;
            }

            this.Grant(reward);
        }

        private void GrantKind(OfferingKind kind)
        {
            if (this.pool == null)
            {
                Debug.LogWarning($"[Reward] No pool to draw {kind}.");
                return;
            }

            var offering = this.pool.DrawOfKind(kind, this.ResolveHost());
            if (offering == null)
            {
                Debug.LogWarning($"[Reward] No {kind} offering could be drawn.");
                return;
            }

            this.Grant(offering);
        }

        private void Grant(IOffering offering)
        {
            if (this.signalBus == null)
            {
                Debug.LogWarning("[Reward] No signal bus, so the offering was not granted.");
                return;
            }

            ISignalBus bus = this.signalBus;
            OfferingGrant.ApplyAsRoomReward(offering, this.ResolveHost(), bus);
        }

        private IPlayer ResolvePlayer()
        {
            return this.playerService != null ? this.playerService.Player : null;
        }

        private IOfferingHost ResolveHost()
        {
            var bound = this.ResolvePlayer()?.OfferingHost;
            if (bound != null)
            {
                return bound;
            }

            return Object.FindFirstObjectByType<OfferingHostBehaviour>();
        }
    }
}
