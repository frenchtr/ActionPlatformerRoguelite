using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rewards
{
    /// <summary>
    /// Distributes rewards. A conversation calls into this service; the dialog graph does not know what a reward is.
    /// The room binds its offering pool while the conversation runs. The player and the signal bus are assets.
    /// </summary>
    [CreateAssetMenu(fileName = "Reward Service", menuName = "Scriptables/Services/Reward Service")]
    public sealed class RewardService : ScriptableObject
    {
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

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

        private IOfferingHost ResolveHost()
        {
            var bound = this.playerService?.Player?.OfferingHost;
            if (bound != null)
            {
                return bound;
            }

            return Object.FindFirstObjectByType<OfferingHostBehaviour>();
        }
    }
}
