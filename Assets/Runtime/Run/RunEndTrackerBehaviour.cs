using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public sealed class RunEndTrackerBehaviour : MonoBehaviour
    {
        [Header("Participants")]
        [SerializeField]
        private HealthBehaviour player;
        [SerializeField]
        private ExperienceBehaviour playerExperience;
        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private RunSession runSession;

        private RunEndTracker tracker;

        public RunEndTracker Tracker => this.tracker;

        public ScriptableSignalBus SignalBus => this.signalBus;

        private void Awake()
        {
            if (this.player == null && GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                this.player = context.PlayerHealth;
            }

            if (this.playerExperience == null && this.player != null)
            {
                this.playerExperience = this.player.GetComponent<ExperienceBehaviour>();
            }

            this.tracker = new RunEndTracker(
                this.player,
                this.playerExperience,
                this.signalBus,
                this.wallet,
                this.runSession);
        }

        private void OnDestroy()
        {
            this.tracker?.Dispose();
        }
    }
}
