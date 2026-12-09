using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.RunEconomy;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Scene wiring for gold-on-kill. Lives beside <see cref="RoomClearGoldGrantBehaviour"/>
    /// and resolves the same wallet and <c>GoldGain</c> multiplier.
    /// </summary>
    public sealed class EnemyGoldDropGrantBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        private EnemyGoldDropGrant grant;

        private void OnEnable()
        {
            this.TryBindGrant();
        }

        private void Start()
        {
            if (this.grant == null)
            {
                this.TryBindGrant();
            }
        }

        private void OnDisable()
        {
            this.grant?.Dispose();
            this.grant = null;
        }

        private void TryBindGrant()
        {
            if (this.grant != null)
            {
                return;
            }

            var wallet = this.ResolveWallet();
            if (this.signalBus == null || wallet == null)
            {
                Debug.LogWarning("[EnemyGoldDropGrantBehaviour] Missing signal bus or wallet.", this);
                return;
            }

            this.grant = new EnemyGoldDropGrant(
                this.signalBus,
                wallet,
                this.Read,
                this.ResolveGoldGainMultiplier);
        }

        private EnemyGoldReading Read(IHasHealth target)
        {
            if (target is not Component component)
            {
                return default;
            }

            var value = component.GetComponent<EnemyGoldValue>();
            if (value == null)
            {
                return default;
            }

            return new EnemyGoldReading
            {
                Found = true,
                Amount = value.Amount,
                WorldPosition = EnemyGoldDropAnchor.WorldPosition(component),
            };
        }

        private float ResolveGoldGainMultiplier()
        {
            IRunRewardScalars scalars = null;
            this.playerService?.Player?.OfferingHost?.TryGet(out scalars);
            return scalars?.GoldGain?.Value ?? 1f;
        }

        private IGoldWallet ResolveWallet()
        {
            if (this.goldWallet != null)
            {
                return this.goldWallet;
            }

            var fromPlayer = this.playerService?.Player?.GoldWallet;
            if (fromPlayer != null)
            {
                return fromPlayer;
            }

            if (this.runMetaBootstrap != null)
            {
                return this.runMetaBootstrap.GoldWallet;
            }

            return null;
        }
    }
}
