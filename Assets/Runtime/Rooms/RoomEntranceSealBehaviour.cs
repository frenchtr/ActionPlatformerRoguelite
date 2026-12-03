using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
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
                : (GameplaySceneContext.TryGet(out var ctx) ? ctx.SignalBus : null);

            if (bus == null)
            {
                Debug.LogWarning("[RoomEntranceSealBehaviour] Missing SignalBus.", this);
                return;
            }

            this.seal?.Dispose();
            this.seal = new RoomEntranceSeal(bus);
        }

        private void OnDisable()
        {
            this.seal?.Dispose();
            this.seal = null;
        }
    }
}
