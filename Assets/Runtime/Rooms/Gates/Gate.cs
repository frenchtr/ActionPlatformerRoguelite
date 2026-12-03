using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates
{
    /// <summary>
    /// Gate throat for chain progression. Door open/close is owned solely by
    /// <see cref="Doors.DoorProximityController"/> on each door.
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

        private bool throatArmed;

        public LevelModule LevelModule => this.levelModule;

        public Trigger ThroatTrigger => this.throatTrigger;

        public Doors.Door WestDoor => this.westDoor;

        public Doors.Door EastDoor => this.eastDoor;

        public Doors.ILockable WestLockable => this.westDoor;

        public Doors.ILockable EastLockable => this.eastDoor;

        public event Action<Gate> PlayerPassedThroat;

        public void SetThroatArmed(bool armed)
        {
            this.throatArmed = armed;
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

        private void OnEnable()
        {
            if (this.throatTrigger != null)
            {
                this.throatTrigger.Entered += this.OnThroatEntered;
            }
        }

        private void OnDisable()
        {
            if (this.throatTrigger != null)
            {
                this.throatTrigger.Entered -= this.OnThroatEntered;
            }
        }

        private void OnThroatEntered(Collider other)
        {
            if (!this.throatArmed || !this.IsPlayer(other))
            {
                return;
            }

            if (this.westDoor != null && this.westDoor.IsLocked)
            {
                return;
            }

            this.PlayerPassedThroat?.Invoke(this);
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

            return other.GetComponentInParent<PlayerCharacterInput>() != null
                   || other.GetComponentInParent<CharacterMovementController>() != null;
        }
    }
}
