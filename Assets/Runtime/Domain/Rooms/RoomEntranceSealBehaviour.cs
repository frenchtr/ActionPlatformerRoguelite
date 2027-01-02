using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Scene composition root for <see cref="RoomEntranceSeal"/>.
    /// </summary>
    public sealed class RoomEntranceSealBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private RoomEntranceSeal seal;

        public RoomEntranceSeal Seal => this.seal;

        private void OnEnable()
        {
            ISignalBus bus = this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;

            if (bus == null)
            {
                Debug.LogWarning("[RoomEntranceSealBehaviour] Missing SignalBus.", this);
                return;
            }

            this.seal?.Dispose();
            this.seal = new RoomEntranceSeal(bus);
        }

        private void Update()
        {
            this.seal?.Tick();
        }

        private void OnDisable()
        {
            this.seal?.Dispose();
            this.seal = null;
        }
    }
}
