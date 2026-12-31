using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public class Lockable : MonoBehaviour, ILockable
    {
        private ISignalBus signalBus;

        public bool IsLocked { get; private set; }

        public void SetLocked(bool state)
        {
            if (this.IsLocked == state)
            {
                return;
            }

            this.IsLocked = state;

            if (state)
            {
                var signal = new LockedSignal()
                {
                    Lockable = this,
                };

                this.signalBus.Publish(signal);
            }
            else
            {
                var signal = new UnlockedSignal()
                {
                    Lockable = this,
                };

                this.signalBus.Publish(signal);
            }
        }

        public void Initialize(ISignalBus signalBus)
        {
            this.signalBus = signalBus;
        }
    }
}
