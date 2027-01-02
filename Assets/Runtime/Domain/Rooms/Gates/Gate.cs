using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core;
using EnvironmentDoor = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.Door;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates
{
    /// <summary>
    /// Gate throat for chain progression and one-way airlock door sealing.
    /// Proximity open/close is owned by <see cref="Doors.DoorProximityController"/> on each door.
    /// </summary>
    public class Gate : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private LevelModule levelModule;

        [SerializeField]
        private Trigger throatTrigger;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private Doors.Door westDoor;

        [SerializeField]
        private Doors.Door eastDoor;

        [Header("Airlock")]
        [SerializeField]
        private bool sealExitUntilPassed = true;

        [SerializeField]
        private GateKind gateKind = GateKind.Normal;

        private bool throatArmed;
        private bool airlockEngaged;
        private bool isCap;
        private bool throatCrossedWhileDisarmed;
        private bool throatSubscribed;
        private Doors.EnvironmentDoorLock westEnvironmentLock;
        private Doors.EnvironmentDoorLock eastEnvironmentLock;
        private Transform westDoorTransform;
        private Transform eastDoorTransform;

        public LevelModule LevelModule => this.levelModule;

        public Trigger ThroatTrigger => this.throatTrigger;

        public Doors.Door WestDoor => this.westDoor;

        public Doors.Door EastDoor => this.eastDoor;

        public Doors.ILockable WestLockable
        {
            get
            {
                this.ResolveDoors();
                return this.westDoor != null ? this.westDoor : this.westEnvironmentLock;
            }
        }

        public Doors.ILockable EastLockable
        {
            get
            {
                this.ResolveDoors();
                return this.eastDoor != null ? this.eastDoor : this.eastEnvironmentLock;
            }
        }

        public bool AirlockEngaged => this.airlockEngaged;

        public GateKind Kind => this.gateKind;

        public bool IsPortal => this.gateKind == GateKind.Portal;

        public event Action<Gate> PlayerPassedThroat;

        public void SetGateKind(GateKind kind)
        {
            this.gateKind = kind;
        }

        public void SetThroatArmed(bool armed)
        {
            this.EnsureThroatSubscribed();
            this.throatArmed = armed;
            if (!armed || this.isCap || this.airlockEngaged)
            {
                return;
            }

            // Crossroads/Shop promote delay can leave the throat disarmed while the player
            // already walked through it and is now blocked on the locked east door.
            if (this.throatCrossedWhileDisarmed
                || this.IsPlayerInThroat()
                || this.IsPlayerPastThroat())
            {
                this.TryPassThroat();
            }
        }

        /// <summary>
        /// Marks this gate instance as a dead-end Cap so airlock behavior never runs on it.
        /// </summary>
        public void MarkAsCap()
        {
            this.isCap = true;
            this.throatArmed = false;
        }

        /// <summary>
        /// Seals the east exit door until the player enters the gate throat, turning
        /// the gate into a one-way airlock. Ignored for Caps and already-passed gates.
        /// </summary>
        public void PrepareAirlock()
        {
            this.EnsureThroatSubscribed();
            if (!this.sealExitUntilPassed || this.isCap || this.airlockEngaged)
            {
                return;
            }

            this.ResolveDoors();
            if (this.EastLockable != null && !this.EastLockable.IsLocked)
            {
                this.EastLockable.Lock(animate: false);
            }
        }

        /// <summary>
        /// Closes and seals the west entrance door and unseals the east exit door once
        /// the player enters the gate. Safe to call repeatedly.
        /// </summary>
        public void EngageAirlock()
        {
            if (this.isCap || this.airlockEngaged)
            {
                return;
            }

            this.airlockEngaged = true;
            this.ResolveDoors();

            if (this.WestLockable != null && !this.WestLockable.IsLocked)
            {
                this.WestLockable.Lock(animate: true);
            }

            this.EastLockable?.Unlock();
        }

        /// <summary>
        /// Puts this gate back to its pre-passage airlock: west door open, east door sealed,
        /// and <see cref="AirlockEngaged"/> clear. <see cref="EngageAirlock"/> ignores later
        /// calls, so a door the room sealed after the player walked through stays shut
        /// until the gate is armed for another run.
        /// </summary>
        public void RearmAirlock()
        {
            if (this.isCap)
            {
                return;
            }

            this.airlockEngaged = false;
            this.ResolveDoors();
            this.WestLockable?.Unlock();
            this.PrepareAirlock();
        }

        /// <summary>
        /// True when a player collider is currently inside the throat.
        /// Catches the case where the player is already past the throat when the run arms it.
        /// </summary>
        public bool IsPlayerInThroat()
        {
            if (this.throatTrigger == null)
            {
                return false;
            }

            var col = this.throatTrigger.GetComponent<Collider>();
            if (col == null)
            {
                return false;
            }

            Collider[] hits;
            if (col is BoxCollider box)
            {
                var triggerTransform = this.throatTrigger.transform;
                var lossyScale = triggerTransform.lossyScale;
                var absScale = new Vector3(
                    Mathf.Abs(lossyScale.x),
                    Mathf.Abs(lossyScale.y),
                    Mathf.Abs(lossyScale.z));
                hits = Physics.OverlapBox(
                    triggerTransform.TransformPoint(box.center),
                    Vector3.Scale(box.size * 0.5f, absScale),
                    triggerTransform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }
            else
            {
                hits = Physics.OverlapBox(
                    col.bounds.center,
                    col.bounds.extents,
                    this.throatTrigger.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            for (var i = 0; i < hits.Length; i++)
            {
                if (this.IsPlayer(hits[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private void Awake()
        {
            this.ResolveDoors();

            if (this.levelModule == null)
            {
                this.levelModule = this.GetComponent<LevelModule>();
            }

            if (this.throatTrigger == null)
            {
                // Prefer an explicit ThroatTrigger child; never steal a door proximity trigger.
                var throat = this.transform.Find("ThroatTrigger");
                if (throat != null)
                {
                    this.throatTrigger = throat.GetComponent<Trigger>();
                }
            }
        }

        /// <summary>Resolves west/east doors when not serialized. Safe to call repeatedly.</summary>
        public void ResolveDoors()
        {
            if (this.westDoor == null)
            {
                this.westDoor = this.FindDoor("DoorWest");
            }

            if (this.eastDoor == null)
            {
                this.eastDoor = this.FindDoor("DoorEast");
            }

            if (this.westDoor == null && this.eastDoor == null
                && (this.westEnvironmentLock == null || this.eastEnvironmentLock == null))
            {
                this.ResolveEnvironmentDoors();
            }

            if (this.westDoor != null)
            {
                this.westDoorTransform = this.westDoor.transform;
            }

            if (this.eastDoor != null)
            {
                this.eastDoorTransform = this.eastDoor.transform;
            }
        }

        private Doors.Door FindDoor(string doorName)
        {
            var child = this.transform.Find($"Geometry/{doorName}") ?? this.transform.Find(doorName);
            if (child != null)
            {
                var door = child.GetComponent<Doors.Door>();
                if (door != null)
                {
                    return door;
                }
            }

            var doors = this.GetComponentsInChildren<Doors.Door>(true);
            for (var i = 0; i < doors.Length; i++)
            {
                if (doors[i].name == doorName)
                {
                    return doors[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Passage prefabs name DoorWest on the east side and DoorEast on the west
        /// side, so bind by world X: west is the lower X, east is the higher X.
        /// </summary>
        private void ResolveEnvironmentDoors()
        {
            EnvironmentDoor west = null;
            EnvironmentDoor east = null;
            var doors = this.GetComponentsInChildren<EnvironmentDoor>(true);
            for (var i = 0; i < doors.Length; i++)
            {
                var door = doors[i];
                if (door == null)
                {
                    continue;
                }

                if (west == null || door.transform.position.x < west.transform.position.x)
                {
                    west = door;
                }

                if (east == null || door.transform.position.x > east.transform.position.x)
                {
                    east = door;
                }
            }

            if (west != null && east != null && west != east)
            {
                this.westEnvironmentLock = Doors.EnvironmentDoorLock.Bind(west);
                this.eastEnvironmentLock = Doors.EnvironmentDoorLock.Bind(east);
                this.westDoorTransform = west.transform;
                this.eastDoorTransform = east.transform;
                return;
            }

            if (this.westEnvironmentLock == null)
            {
                var namedWest = this.FindEnvironmentDoor("DoorWest") ?? west;
                this.westEnvironmentLock = Doors.EnvironmentDoorLock.Bind(namedWest);
                this.westDoorTransform = namedWest != null ? namedWest.transform : null;
            }

            if (this.eastEnvironmentLock == null)
            {
                var namedEast = this.FindEnvironmentDoor("DoorEast") ?? east;
                this.eastEnvironmentLock = Doors.EnvironmentDoorLock.Bind(namedEast);
                this.eastDoorTransform = namedEast != null ? namedEast.transform : null;
            }
        }

        private EnvironmentDoor FindEnvironmentDoor(string doorName)
        {
            var child = this.transform.Find($"Doors/{doorName}")
                        ?? this.transform.Find($"Geometry/{doorName}")
                        ?? this.transform.Find(doorName);
            if (child != null)
            {
                var door = child.GetComponent<EnvironmentDoor>();
                if (door != null)
                {
                    return door;
                }
            }

            var doors = this.GetComponentsInChildren<EnvironmentDoor>(true);
            for (var i = 0; i < doors.Length; i++)
            {
                if (doors[i].name == doorName)
                {
                    return doors[i];
                }
            }

            return null;
        }

        private void Start()
        {
            this.PrepareAirlock();
        }

        private void OnEnable()
        {
            this.EnsureThroatSubscribed();
        }

        private void OnDisable()
        {
            if (this.throatSubscribed && this.throatTrigger != null)
            {
                this.throatTrigger.Entered -= this.OnThroatEntered;
            }

            this.throatSubscribed = false;
        }

        private void EnsureThroatSubscribed()
        {
            if (this.throatSubscribed)
            {
                return;
            }

            if (this.throatTrigger == null)
            {
                var throat = this.transform.Find("ThroatTrigger");
                if (throat != null)
                {
                    this.throatTrigger = throat.GetComponent<Trigger>();
                }
            }

            if (this.throatTrigger == null)
            {
                return;
            }

            this.throatTrigger.Entered += this.OnThroatEntered;
            this.throatSubscribed = true;
        }

        private void OnThroatEntered(Collider other)
        {
            if (this.isCap || !this.IsPlayer(other))
            {
                return;
            }

            if (this.WestLockable != null && this.WestLockable.IsLocked)
            {
                return;
            }

            if (this.throatArmed)
            {
                this.TryPassThroat();
                return;
            }

            // Remember the crossing so SetThroatArmed can catch up after a late seam wire
            // (common after Crossroads → Shop when promote races ahead of Gate arming).
            this.throatCrossedWhileDisarmed = true;

            // Standalone scenes (e.g. Prototype) have no RunController to arm the throat;
            // still engage the airlock there, while RunController-managed gates wait until armed.
            if (!RunPresence.IsPresent)
            {
                this.TryPassThroat();
            }
        }

        private void TryPassThroat()
        {
            if (this.isCap || this.airlockEngaged)
            {
                return;
            }

            if (this.WestLockable != null && this.WestLockable.IsLocked)
            {
                return;
            }

            this.throatCrossedWhileDisarmed = false;
            this.PlayerPassedThroat?.Invoke(this);
            this.EngageAirlock();
        }

        /// <summary>
        /// True when the player is east of the throat (already walking into the locked exit door).
        /// Side-view chain travels +X.
        /// </summary>
        public bool IsPlayerPastThroat()
        {
            if (this.throatTrigger == null || this.airlockEngaged)
            {
                return false;
            }

            var throatCollider = this.throatTrigger.GetComponent<Collider>();
            if (throatCollider == null)
            {
                return false;
            }

            var player = FindPlayerTransform();
            if (player == null)
            {
                return false;
            }

            var throatMaxX = throatCollider.bounds.max.x;
            if (player.position.x < throatMaxX)
            {
                return false;
            }

            // Stay within the gate module's east reach so rooms further east do not false-trigger.
            if (this.eastDoorTransform != null)
            {
                return player.position.x <= this.eastDoorTransform.position.x + 2f;
            }

            return player.position.x <= throatMaxX + 8f;
        }

        private Transform FindPlayerTransform()
        {
            if (!string.IsNullOrEmpty(this.playerTag))
            {
                try
                {
                    var tagged = GameObject.FindGameObjectWithTag(this.playerTag);
                    if (tagged != null)
                    {
                        return tagged.transform;
                    }
                }
                catch (UnityException)
                {
                    // Tag may be undefined in isolated EditMode fixtures.
                }
            }

            var input = FindAnyObjectByType<PlayerCharacterInput>(FindObjectsInactive.Exclude);
            return input != null ? input.transform : null;
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(this.playerTag)
                && (other.CompareTag(this.playerTag) || other.transform.root.CompareTag(this.playerTag)))
            {
                return true;
            }

            // Do not match CharacterMovementController: enemies share it and would false-trigger the throat.
            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }
    }
}
