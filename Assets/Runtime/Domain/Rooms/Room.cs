using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Gates;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms
{
    /// <summary>
    /// Thin room identity composed with <see cref="LevelModule"/> on the same GameObject.
    /// Exposes type, id, and enter detection only.
    /// Spatial place identity — combat waves live under <c>Assets/Runtime/Content/Encounters</c> (encounter).
    /// </summary>
    public class Room : MonoBehaviour, IRoomIdentity
    {
        [Header("Identity")]
        [SerializeField]
        private RoomType roomType = RoomType.Horde;

        [SerializeField]
        private string roomId;

        [Header("Dependencies")]
        [SerializeField]
        private LevelModule levelModule;

        [SerializeField]
        private Trigger enterTrigger;

        [Tooltip("Optional outer trigger that fires RoomApproachSignal before enter (music crossfade).")]
        [SerializeField]
        private Trigger approachTrigger;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private static readonly List<Room> ActiveRoomList = new();
        private bool triggersSubscribed;

        public static IReadOnlyList<Room> ActiveRooms => ActiveRoomList;

        public RoomType RoomType => this.roomType;

        public string RoomId => this.roomId;

        public LevelModule LevelModule => this.levelModule;

        public event Action<Room> PlayerEntered;

        public event Action<Room> PlayerApproached;

        /// <summary>
        /// False until the run unlocks this room (player passed the preceding Gate).
        /// Encounter directors stay dormant while locked.
        /// </summary>
        public bool InhabitantsUnlocked { get; private set; }

        public void Configure(RoomType type, string id = null)
        {
            this.roomType = type;
            if (!string.IsNullOrEmpty(id))
            {
                this.roomId = id;
            }
        }

        /// <summary>
        /// Ends inhabitant dormancy for this room. Safe to call more than once.
        /// </summary>
        public void UnlockInhabitants()
        {
            if (this.InhabitantsUnlocked)
            {
                return;
            }

            this.InhabitantsUnlocked = true;
            if (EncountersAccess.Current != null)
            {
                EncountersAccess.Current.Arm(this);
            }
            else
            {
                RoomDormancy.WakeEncounters(this);
            }
            Debug.Log($"[Room] Unlocked inhabitants for '{this.roomId}' ({this.roomType}).", this);
        }

        /// <summary>
        /// True when a player collider is currently inside the enter trigger.
        /// Used to catch the race where the player arrives before the run wires <see cref="PlayerEntered"/>.
        /// </summary>
        public bool IsPlayerInside()
        {
            this.EnsureReady();
            if (this.enterTrigger == null)
            {
                return false;
            }

            var col = this.enterTrigger.GetComponent<Collider>();
            if (col == null)
            {
                return false;
            }

            Collider[] hits;
            if (col is BoxCollider box)
            {
                var triggerTransform = this.enterTrigger.transform;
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
                    this.enterTrigger.transform.rotation,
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
            this.ResolveDependencies();
        }

        private void OnEnable()
        {
            this.EnsureReady();
        }

        private void OnDisable()
        {
            if (this.triggersSubscribed && this.enterTrigger != null)
            {
                this.enterTrigger.Entered -= this.OnEnterTriggerEntered;
            }

            if (this.triggersSubscribed && this.approachTrigger != null)
            {
                this.approachTrigger.Entered -= this.OnApproachTriggerEntered;
            }

            this.triggersSubscribed = false;
            ActiveRoomList.Remove(this);
            this.ResolveBus()?.Publish(new RoomUnloadedSignal { Room = this });
        }

        private void EnsureReady()
        {
            this.ResolveDependencies();

            if (!ActiveRoomList.Contains(this))
            {
                ActiveRoomList.Add(this);
            }

            if (this.triggersSubscribed)
            {
                return;
            }

            if (this.enterTrigger != null)
            {
                this.enterTrigger.Entered += this.OnEnterTriggerEntered;
            }

            if (this.approachTrigger != null)
            {
                this.approachTrigger.Entered += this.OnApproachTriggerEntered;
            }

            this.triggersSubscribed = true;
            this.ResolveBus()?.Publish(new RoomLoadedSignal { Room = this });
        }

        /// <summary>Gate on the module linked west of this room.</summary>
        public Gate GetWestGate()
        {
            var west = this.levelModule != null ? this.levelModule.LinkedPrevious : null;
            return ResolveGate(west);
        }

        /// <summary>Gate on the module linked east of this room.</summary>
        public Gate GetEastGate()
        {
            var east = this.levelModule != null ? this.levelModule.LinkedNext : null;
            return ResolveGate(east);
        }

        /// <summary>Environment door on this room shell, named <c>DoorWest</c> or <c>DoorEast</c>.</summary>
        public TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.Door GetEnvironmentDoor(
            string doorName)
        {
            if (string.IsNullOrEmpty(doorName))
            {
                return null;
            }

            var child = this.transform.Find($"Doors/{doorName}") ?? this.transform.Find(doorName);
            if (child != null)
            {
                var door = child.GetComponent<TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.Door>();
                if (door != null)
                {
                    return door;
                }
            }

            var doors = this.GetComponentsInChildren<TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.Door>(true);
            for (var i = 0; i < doors.Length; i++)
            {
                if (doors[i].name == doorName)
                {
                    return doors[i];
                }
            }

            return null;
        }

        internal void NotifyLinksChanged()
        {
            this.ResolveBus()?.Publish(new RoomLinksChangedSignal { Room = this });
        }

        private static Gate ResolveGate(LevelModule module)
        {
            if (module == null)
            {
                return null;
            }

            return module.GetComponent<Gate>() ?? module.GetComponentInChildren<Gate>(true);
        }

        private ISignalBus ResolveBus()
        {
            return this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;
        }

        private void ResolveDependencies()
        {
            if (this.levelModule == null)
            {
                this.levelModule = this.GetComponent<LevelModule>();
            }

            if (this.enterTrigger == null)
            {
                var child = this.transform.Find("EnterTrigger");
                if (child != null)
                {
                    this.enterTrigger = child.GetComponent<Trigger>();
                }
            }

            if (this.approachTrigger == null)
            {
                var child = this.transform.Find("ApproachTrigger");
                if (child != null)
                {
                    this.approachTrigger = child.GetComponent<Trigger>();
                }
            }

            if (string.IsNullOrEmpty(this.roomId))
            {
                this.roomId = this.gameObject.name;
            }
        }

        private void OnApproachTriggerEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.PlayerApproached?.Invoke(this);
            this.ResolveBus()?.Publish(new RoomApproachSignal
            {
                Room = this,
                RoomType = this.roomType,
            });
        }

        private void OnEnterTriggerEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.PlayerEntered?.Invoke(this);
            this.ResolveBus()?.Publish(new RoomEnteredSignal { Room = this });
        }

        private bool IsPlayer(Collider other)
        {
            if (other == null)
            {
                return false;
            }

            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                return true;
            }

            // Do not match CharacterMovementController: enemies share it and would false-trigger room entry.
            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }
    }
}
