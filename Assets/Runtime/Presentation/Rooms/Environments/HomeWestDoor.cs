using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Environments
{
    /// <summary>
    /// Keeps Home's west door shut until the run is cleared. After the player
    /// walks through it, the door shuts again.
    /// </summary>
    public class HomeWestDoor : MonoBehaviour
    {
        private static bool runCleared;

        [SerializeField]
        private Door door;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private OpenOnTriggerBehaviour openOnTrigger;
        private Trigger trigger;
        private bool subscribed;
        private bool waitingForPassage;
        private bool passed;
        private float entryX;
        private RunEndTrackerBehaviour runEndTracker;

        private void Awake()
        {
            if (this.door == null)
            {
                this.door = FindWestDoor(this.transform);
            }
        }

        private void OnEnable()
        {
            this.ResolveDoorParts();
            this.Subscribe();

            if (runCleared && !this.passed)
            {
                this.Unlock();
            }
            else
            {
                this.Lock();
            }
        }

        private void OnDisable()
        {
            this.Unsubscribe();
            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnTriggerEntered;
                this.trigger.Exited -= this.OnTriggerExited;
            }
        }

        private void Update()
        {
            if (!runCleared)
            {
                return;
            }

            if (this.runEndTracker == null)
            {
                this.runEndTracker = Object.FindAnyObjectByType<RunEndTrackerBehaviour>(FindObjectsInactive.Include);
            }

            if (this.runEndTracker == null || this.runEndTracker.Tracker == null || this.runEndTracker.Tracker.HasEnded)
            {
                return;
            }

            runCleared = false;
            this.passed = false;
            this.waitingForPassage = false;
            this.Lock();
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            if (signal.Outcome != RunOutcome.Victory)
            {
                return;
            }

            runCleared = true;
            if (!this.passed)
            {
                this.Unlock();
            }
        }

        private void OnTriggerEntered(Collider collider)
        {
            if (!this.waitingForPassage || !this.IsPlayer(collider))
            {
                return;
            }

            this.entryX = collider.transform.position.x;
        }

        private void OnTriggerExited(Collider collider)
        {
            if (!this.waitingForPassage || !this.IsPlayer(collider))
            {
                return;
            }

            if (!PassedThrough(this.entryX, collider.transform.position.x, this.door.transform.position.x))
            {
                return;
            }

            this.passed = true;
            this.waitingForPassage = false;
            this.Lock();
        }

        internal static bool PassedThrough(float entryX, float exitX, float doorX)
        {
            return (entryX - doorX) * (exitX - doorX) < 0f;
        }

        private void Lock()
        {
            this.waitingForPassage = false;
            this.openOnTrigger?.SetLocked(true);
        }

        private void Unlock()
        {
            this.waitingForPassage = true;
            this.openOnTrigger?.SetLocked(false);
        }

        private void ResolveDoorParts()
        {
            if (this.door == null)
            {
                return;
            }

            this.openOnTrigger = this.door.GetComponent<OpenOnTriggerBehaviour>();
            this.trigger = this.door.GetComponentInChildren<Trigger>(true);
            if (this.trigger != null)
            {
                this.trigger.Entered -= this.OnTriggerEntered;
                this.trigger.Exited -= this.OnTriggerExited;
                this.trigger.Entered += this.OnTriggerEntered;
                this.trigger.Exited += this.OnTriggerExited;
            }
        }

        private void Subscribe()
        {
            if (this.subscribed || this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!this.subscribed || this.signalBus == null)
            {
                return;
            }

            ((ISignalBus)this.signalBus).Unsubscribe<RunEndedSignal>(this.OnRunEnded);
            this.subscribed = false;
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            return other.CompareTag("Player") || other.transform.root.CompareTag("Player");
        }

        private static Door FindWestDoor(Transform root)
        {
            Door west = null;
            var westX = float.PositiveInfinity;
            var doors = root.GetComponentsInChildren<Door>(true);
            for (var i = 0; i < doors.Length; i++)
            {
                var candidate = doors[i];
                var x = root.InverseTransformPoint(candidate.transform.position).x;
                if (x >= westX)
                {
                    continue;
                }

                west = candidate;
                westX = x;
            }

            return west;
        }
    }
}
