using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    /// <summary>
    /// Gold this enemy pays when it dies. Credits the player's wallet on
    /// <see cref="DiedSignal"/> for this body.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class EnemyGoldValue : MonoBehaviour
    {
        [SerializeField]
        [Min(0)]
        private int amount;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        private HealthBehaviour health;
        private bool paid;

        public int Amount => this.amount;

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            this.health = this.GetComponent<HealthBehaviour>();
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.paid || this.amount <= 0 || !ReferenceEquals(signal.Target, this.health))
            {
                return;
            }

            var wallet = RunGoldAccess.Wallet;
            if (wallet == null)
            {
                return;
            }

            var grant = EnemyGoldDropGrant.Scale(this.amount, this.ResolveGoldGainMultiplier());
            if (grant <= 0)
            {
                return;
            }

            this.paid = true;
            wallet.Add(grant);
        }

        private float ResolveGoldGainMultiplier()
        {
            IRunRewardScalars scalars = null;
            RunHostAccess.FromPlayer(this.playerService?.Player)?.TryGet(out scalars);
            return scalars?.GoldGain?.Value ?? 1f;
        }
    }
}
