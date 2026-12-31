using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Scene host that owns a <see cref="RoomExitSeal"/> for the lifetime of the component.
    /// </summary>
    public sealed class RoomExitSealBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private RoomExitSeal seal;

        public RoomExitSeal Seal => this.seal;

        private void OnEnable()
        {
            ISignalBus bus = this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;

            if (bus == null)
            {
                Debug.LogWarning("[RoomExitSealBehaviour] Missing SignalBus.", this);
                return;
            }

            this.seal?.Dispose();
            this.seal = new RoomExitSeal(bus);
        }

        private void OnDisable()
        {
            this.seal?.Dispose();
            this.seal = null;
        }
    }
}
