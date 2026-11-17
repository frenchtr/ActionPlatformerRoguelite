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

        private bool throatArmed;

        public LevelModule LevelModule => this.levelModule;

        public Trigger ThroatTrigger => this.throatTrigger;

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

        private void Awake()
        {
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

            // Enemies share CharacterMovementController — do not treat them as the player
            // or Gate throat / catch-up can advance the chain while the real player is still in Hub.
            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }
    }
}
