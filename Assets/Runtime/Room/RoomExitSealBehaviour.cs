using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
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
                : (GameplaySceneContext.TryGet(out var ctx) ? ctx.SignalBus : null);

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
