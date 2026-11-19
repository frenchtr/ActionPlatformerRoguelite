using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Thin room identity composed with <see cref="LevelModule"/> on the same GameObject.
    /// Exposes type, id, and enter detection only.
    /// Spatial place identity — combat waves live under <c>Assets/Runtime/Room</c> (encounter).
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

        public RoomType RoomType => this.roomType;

        public string RoomId => this.roomId;

        public LevelModule LevelModule => this.levelModule;

        public event Action<Room> PlayerEntered;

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
            RoomDormancy.WakeEncounters(this);
            Debug.Log($"[Room] Unlocked inhabitants for '{this.roomId}' ({this.roomType}).", this);
        }

        /// <summary>
        /// True when a player collider is currently inside the enter trigger.
        /// Used to catch the race where the player arrives before the run wires <see cref="PlayerEntered"/>.
        /// </summary>
        public bool IsPlayerInside()
        {
            if (this.enterTrigger == null)
            {
                return false;
            }

            var col = this.enterTrigger.GetComponent<Collider>();
            if (col == null)
            {
                return false;
            }

            var hits = Physics.OverlapBox(
                col.bounds.center,
                col.bounds.extents,
                this.enterTrigger.transform.rotation,
                ~0,
                QueryTriggerInteraction.Collide);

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
            if (this.enterTrigger != null)
            {
                this.enterTrigger.Entered += this.OnEnterTriggerEntered;
            }
        }

        private void OnDisable()
        {
            if (this.enterTrigger != null)
            {
                this.enterTrigger.Entered -= this.OnEnterTriggerEntered;
            }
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

            if (string.IsNullOrEmpty(this.roomId))
            {
                this.roomId = this.gameObject.name;
            }
        }

        private void OnEnterTriggerEntered(Collider other)
        {
            if (!this.IsPlayer(other))
            {
                return;
            }

            this.PlayerEntered?.Invoke(this);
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

            return other.GetComponentInParent<PlayerCharacterInput>() != null
                   || other.GetComponentInParent<CharacterMovementController>() != null;
        }
    }
}
