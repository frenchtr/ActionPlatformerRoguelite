using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// Scene wiring for flat gold-on-room-clear. Lives in the run shell / hub shell.
    /// </summary>
    public sealed class RoomClearGoldGrantBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GoldWallet wallet;

        [SerializeField]
        [Min(0)]
        private int amountPerClear = 25;

        private RoomClearGoldGrant grant;

        private void OnEnable()
        {
            if (this.signalBus == null || this.wallet == null)
            {
                Debug.LogWarning("[RoomClearGoldGrantBehaviour] Missing signal bus or wallet.", this);
                return;
            }

            this.grant = new RoomClearGoldGrant(this.signalBus, this.wallet, this.amountPerClear);
        }

        private void OnDisable()
        {
            this.grant?.Dispose();
            this.grant = null;
        }
    }
}
