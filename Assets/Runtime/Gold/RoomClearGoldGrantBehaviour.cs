using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Scene wiring for flat gold-on-room-clear. Lives in the run shell / hub shell.
    /// Resolves the in-run wallet from the bound ApplicationService / player wallet.
    /// </summary>
    public sealed class RoomClearGoldGrantBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ApplicationService applicationService;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        [Min(0)]
        private int amountPerClear = 25;

        private RoomClearGoldGrant grant;

        private void OnEnable()
        {
            var wallet = this.ResolveWallet();
            if (this.signalBus == null || wallet == null)
            {
                Debug.LogWarning("[RoomClearGoldGrantBehaviour] Missing signal bus or wallet.", this);
                return;
            }

            this.grant = new RoomClearGoldGrant(this.signalBus, wallet, this.amountPerClear);
        }

        private void OnDisable()
        {
            this.grant?.Dispose();
            this.grant = null;
        }

        private IGoldWallet ResolveWallet()
        {
            if (this.goldWallet != null)
            {
                return this.goldWallet;
            }

            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.applicationService != null && this.applicationService.GoldWallet != null)
            {
                return this.applicationService.GoldWallet;
            }

            if (this.runMetaBootstrap != null)
            {
                return this.runMetaBootstrap.GoldWallet;
            }

            return null;
        }
    }
}
