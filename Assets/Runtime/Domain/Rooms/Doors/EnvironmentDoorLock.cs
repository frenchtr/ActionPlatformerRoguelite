using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    /// <summary>
    /// Adapts an environment door's <see cref="OpenOnTriggerBehaviour"/> lock to
    /// the passage <see cref="ILockable"/> used by room and gate seals.
    /// </summary>
    public sealed class EnvironmentDoorLock : MonoBehaviour, ILockable
    {
        private OpenOnTriggerBehaviour openOnTrigger;

        public bool IsLocked => this.ResolveTrigger() != null && this.openOnTrigger.IsLocked;

        public bool HasOccupants => this.ResolveTrigger() != null && this.openOnTrigger.HasOccupants;

        public static EnvironmentDoorLock Bind(Component door)
        {
            return door == null ? null : Bind(door.gameObject);
        }

        public static EnvironmentDoorLock Bind(GameObject doorObject)
        {
            if (doorObject == null)
            {
                return null;
            }

            var trigger = doorObject.GetComponent<OpenOnTriggerBehaviour>();
            if (trigger == null)
            {
                return null;
            }

            var lockable = doorObject.GetComponent<EnvironmentDoorLock>();
            if (lockable == null)
            {
                lockable = doorObject.AddComponent<EnvironmentDoorLock>();
            }

            lockable.openOnTrigger = trigger;
            return lockable;
        }

        public void Lock(bool animate = true)
        {
            _ = animate;
            var trigger = this.ResolveTrigger();
            if (trigger == null)
            {
                return;
            }

            var wasLocked = trigger.IsLocked;
            trigger.SetLocked(true);
            if (!wasLocked)
            {
                this.ResolveBus()?.Publish(new DoorLockedSignal { Target = this });
            }
        }

        public void Unlock()
        {
            var trigger = this.ResolveTrigger();
            if (trigger == null || !trigger.IsLocked)
            {
                return;
            }

            trigger.SetLocked(false);
            this.ResolveBus()?.Publish(new DoorUnlockedSignal { Target = this });
        }

        private OpenOnTriggerBehaviour ResolveTrigger()
        {
            if (this.openOnTrigger == null)
            {
                this.openOnTrigger = this.GetComponent<OpenOnTriggerBehaviour>();
            }

            return this.openOnTrigger;
        }

        private ISignalBus ResolveBus()
        {
            return SignalBusAccess.Current;
        }
    }
}
