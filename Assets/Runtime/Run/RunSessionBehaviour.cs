using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public sealed class RunSessionBehaviour : MonoBehaviour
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

        private RunSession session;

        public RunSession Session => this.session;

        private void Awake()
        {
            if (this.player == null)
            {
                this.player = UnityEngine.Object.FindFirstObjectByType<HealthBehaviour>();
            }

            if (this.playerExperience == null && this.player != null)
            {
                this.playerExperience = this.player.GetComponent<ExperienceBehaviour>();
            }

            this.session = new RunSession(this.player, this.playerExperience, this.signalBus, this.wallet);
        }

        private void OnDestroy()
        {
            this.session?.Dispose();
        }
    }
}
