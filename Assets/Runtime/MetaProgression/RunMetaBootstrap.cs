using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    /// <summary>
    /// Applies owned meta upgrades when a run scene starts (starting gold + Max HP).
    /// Runs after <see cref="HealthBehaviour"/> Start so base Reset has already fired.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class RunMetaBootstrap : MonoBehaviour
    {
        [SerializeField]
        private MetaProgressionService metaProgression;
        [SerializeField]
        private HealthBehaviour player;

        private GoldWallet goldWallet;

        public IGoldWallet GoldWallet => this.goldWallet;

        private void Awake()
        {
            this.ResolveDependencies();
            this.goldWallet = new GoldWallet();
        }

        private void Start()
        {
            this.ResolveDependencies();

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

            this.metaProgression.ApplyOwnedUpgrades(this.goldWallet, this.player.Health);
            Debug.Log(
                $"[RunMetaBootstrap] Applied meta upgrades. gold={this.goldWallet.Balance} maxHp={this.player.Health.Maximum.Value}",
                this);
        }

        private void ResolveDependencies()
        {
            if (this.metaProgression == null && ApplicationManager.Instance != null)
            {
                this.metaProgression = ApplicationManager.Instance.Service?.MetaProgression as MetaProgressionService;
            }

            if (this.player == null)
            {
                this.player = UnityEngine.Object.FindFirstObjectByType<HealthBehaviour>();
            }
        }
    }
}
