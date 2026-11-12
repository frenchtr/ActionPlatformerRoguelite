using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Thin room identity composed with <see cref="LevelModule"/> on the same GameObject.
    /// Clear / lock behavior is handled elsewhere; this only exposes type, id, and enter detection.
    /// </summary>
    public class Room : MonoBehaviour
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

        public void Configure(RoomType type, string id = null)
        {
            this.roomType = type;
            if (!string.IsNullOrEmpty(id))
            {
                this.roomId = id;
            }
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
