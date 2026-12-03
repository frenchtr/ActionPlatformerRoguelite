using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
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
        private OfferingHostBehaviour offeringHost;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        public Transform Root => this.transform;

        public HealthBehaviour Health => this.health;

        public OfferingHostBehaviour OfferingHost => this.offeringHost;

        public GoldWalletBehaviour GoldWallet => this.goldWallet;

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

            if (this.offeringHost == null)
            {
                this.offeringHost = this.GetComponent<OfferingHostBehaviour>()
                    ?? this.GetComponentInChildren<OfferingHostBehaviour>(true);
            }

            if (this.goldWallet == null)
            {
                this.goldWallet = this.GetComponent<GoldWalletBehaviour>()
                    ?? this.GetComponentInChildren<GoldWalletBehaviour>(true);
            }
        }
    }
}
