using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Run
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
                this.player = VitalsAccess.PlayerHealth(this.playerService);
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
