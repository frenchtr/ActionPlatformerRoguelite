using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Gates
{
    /// <summary>
    /// Gate coordinator over doors plus a throat trigger for chain progression.
    /// Proximity open/close lives on each <see cref="DoorProximityController"/>.
    /// </summary>
    public class Gate : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField]
        private LevelModule levelModule;

        [SerializeField]
        private Door[] doors = Array.Empty<Door>();

        [SerializeField]
        private DoorProximityController[] proximityControllers = Array.Empty<DoorProximityController>();

        [SerializeField]
        private Trigger throatTrigger;

        [SerializeField]
        private string playerTag = "Player";

        private bool throatArmed;

        public LevelModule LevelModule => this.levelModule;

        public Trigger ThroatTrigger => this.throatTrigger;

        public IReadOnlyList<Door> Doors => this.doors;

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

            var hits = Physics.OverlapBox(
                col.bounds.center,
                col.bounds.extents,
                this.throatTrigger.transform.rotation,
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

        /// <summary>Room start: close and lock both doors.</summary>
        public void LockDoors()
        {
            this.EnsureDoors();
            for (var i = 0; i < this.doors.Length; i++)
            {
                this.doors[i]?.Lock();
            }
        }

        /// <summary>Unlock doors; proximity controllers sync if they have occupants.</summary>
        public void UnlockDoors()
        {
            this.EnsureDoors();
            for (var i = 0; i < this.doors.Length; i++)
            {
                this.doors[i]?.Unlock();
            }
        }

        /// <summary>Room clear: unlock, open, and suspend proximity until released.</summary>
        public void ForceOpenDoors()
        {
            this.EnsureDoors();
            this.EnsureProximityControllers();
            for (var i = 0; i < this.proximityControllers.Length; i++)
            {
                this.proximityControllers[i]?.Suspend();
            }

            for (var i = 0; i < this.doors.Length; i++)
            {
                var door = this.doors[i];
                if (door == null)
                {
                    continue;
                }

                door.Unlock();
                door.SnapOpen();
            }
        }

        /// <summary>After the player passes, return doors to proximity open/close.</summary>
        public void ReleaseDoorsToProximity()
        {
            this.EnsureProximityControllers();
            for (var i = 0; i < this.proximityControllers.Length; i++)
            {
                this.proximityControllers[i]?.Resume();
            }
        }

        /// <summary>
        /// Permanently close and lock — used when the player has crossed a gate that must
        /// never reopen (rear seals / hub exit after leaving).
        /// </summary>
        public void SealPermanently()
        {
            this.EnsureProximityControllers();
            for (var i = 0; i < this.proximityControllers.Length; i++)
            {
                this.proximityControllers[i]?.Suspend();
            }

            this.LockDoors();
        }

        public async UniTask OpenAsync()
        {
            this.EnsureDoors();
            var tasks = new UniTask[this.doors.Length];
            for (var i = 0; i < this.doors.Length; i++)
            {
                tasks[i] = this.doors[i] != null ? this.doors[i].Open() : UniTask.CompletedTask;
            }

            await UniTask.WhenAll(tasks);
        }

        public async UniTask CloseAsync()
        {
            this.EnsureDoors();
            var tasks = new UniTask[this.doors.Length];
            for (var i = 0; i < this.doors.Length; i++)
            {
                tasks[i] = this.doors[i] != null ? this.doors[i].Close() : UniTask.CompletedTask;
            }

            await UniTask.WhenAll(tasks);
        }

        private void Awake()
        {
            if (this.levelModule == null)
            {
                this.levelModule = this.GetComponent<LevelModule>();
            }

            this.EnsureDoors();
            this.EnsureProximityControllers();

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

        private void EnsureDoors()
        {
            if (this.doors != null && this.doors.Length > 0)
            {
                return;
            }

            this.doors = this.GetComponentsInChildren<Door>(true);
        }

        private void EnsureProximityControllers()
        {
            if (this.proximityControllers != null && this.proximityControllers.Length > 0)
            {
                return;
            }

            this.proximityControllers = this.GetComponentsInChildren<DoorProximityController>(true);
        }

        private void OnThroatEntered(Collider other)
        {
            if (!this.throatArmed || !this.IsPlayer(other))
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
