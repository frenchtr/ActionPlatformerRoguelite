using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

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

        [SerializeField]
        private ScriptablePlayerService playerService;

        private RunEndTracker tracker;

        public RunEndTracker Tracker => this.tracker;

        public ScriptableSignalBus SignalBus => this.signalBus;

        private void Awake()
        {
            if (this.player == null)
            {
                this.player = this.playerService?.Player?.Health;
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
