using TravisRFrench.ActionPlatformerRoguelite.Domain.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;
using UnityEngine.Serialization;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    /// <summary>
    /// Player root composition that registers into <see cref="ScriptablePlayerService"/>.
    /// </summary>
    [DefaultExecutionOrder(-4000)]
    public sealed class PlayerCharacter : MonoBehaviour, IPlayer
    {
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private HealthBehaviour health;

        [SerializeField]
        [FormerlySerializedAs("offeringHost")]
        private RunHostBehaviour runHost;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        public Transform Root => this.transform;

        public bool IsDefeated =>
            this.health != null && this.health.Health != null && this.health.Health.IsDead;

        internal HealthBehaviour Health => this.health;

        internal RunHostBehaviour RunHost => this.runHost;

        internal GoldWalletBehaviour GoldWallet => this.goldWallet;

        private void Awake()
        {
            this.ResolveReferences();
            this.playerService?.Bind(this);
        }

        private void OnDestroy()
        {
            this.playerService?.Clear(this);
        }

        private void ResolveReferences()
        {
            if (this.health == null)
            {
                this.health = this.GetComponent<HealthBehaviour>()
                    ?? this.GetComponentInChildren<HealthBehaviour>(true);
            }

            if (this.runHost == null)
            {
                this.runHost = this.GetComponent<RunHostBehaviour>()
                    ?? this.GetComponentInChildren<RunHostBehaviour>(true);
            }

            if (this.goldWallet == null)
            {
                this.goldWallet = this.GetComponent<GoldWalletBehaviour>()
                    ?? this.GetComponentInChildren<GoldWalletBehaviour>(true);
            }
        }
    }
}
