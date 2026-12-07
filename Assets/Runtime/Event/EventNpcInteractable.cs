using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Event
{
    /// <summary>
    /// Event NPC. While the player stands in the trigger, press Interact to open a dialog.
    /// Choosing an option clears the room once and unseals the east exit. No offering.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class EventNpcInteractable : MonoBehaviour
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private string promptLabel = "[E] Talk";

        [SerializeField]
        private string npcLine =
            "Careful, traveler. The dark here is hungry, and I have only the one light left to burn. Tell me what you carry, and I'll trade you something for it.";

        [SerializeField]
        private string optionGrudge = "I carry a grudge.";

        [SerializeField]
        private string optionWound = "I carry a wound.";

        [SerializeField]
        private string optionNothing = "I carry nothing at all.";

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool dialogOpen;
        private bool cleared;

        public bool IsCleared => this.cleared;

        private void Awake()
        {
            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }
        }

        private void OnEnable()
        {
            if (this.actions == null)
            {
                return;
            }

            var map = this.actions.FindActionMap("Player", throwIfNotFound: false);
            this.interact = map?.FindAction("Interact", throwIfNotFound: false);
            this.interact?.Enable();
        }

        private void OnDisable()
        {
            this.interact = null;
            this.playerInRange = false;
            this.PublishPrompt(false);
        }

        private void Update()
        {
            if (this.cleared || this.dialogOpen || this.IsInputLocked())
            {
                this.PublishPrompt(false);
                return;
            }

            this.RefreshPlayerInRange();

            if (!this.playerInRange)
            {
                this.PublishPrompt(false);
                return;
            }

            this.PublishPrompt(true);

            if (this.interact != null && this.interact.WasPressedThisFrame())
            {
                this.TryOpenDialog();
            }
        }

        /// <summary>
        /// Opens the dialog overlay. The room stays sealed until a choice calls <see cref="TryClear"/>.
        /// </summary>
        public bool TryOpenDialog()
        {
            if (this.cleared || this.dialogOpen || this.IsInputLocked())
            {
                return false;
            }

            if (this.uiService == null
                || !this.uiService.PushEventDialog(
                    this.npcLine,
                    this.optionGrudge,
                    this.optionWound,
                    this.optionNothing,
                    this.OnDialogChosen))
            {
                return false;
            }

            this.dialogOpen = true;
            this.PublishPrompt(false);
            ISignalBus acceptedBus = this.signalBus;
            acceptedBus?.Publish(new InteractAcceptedSignal { Source = this });
            return true;
        }

        private void OnDialogChosen(int optionIndex)
        {
            if (optionIndex < 0 || this.cleared)
            {
                return;
            }

            this.dialogOpen = false;
            this.TryClear();
        }

        /// <summary>
        /// Publishes one <see cref="RoomClearedSignal"/> for the parent room, the same
        /// clear combat rooms publish, so the banner, stinger, and gold grant run.
        /// A second call does nothing.
        /// </summary>
        public bool TryClear()
        {
            if (this.cleared)
            {
                return false;
            }

            var roomId = this.ResolveRoomId();
            if (string.IsNullOrEmpty(roomId) || this.signalBus == null)
            {
                return false;
            }

            this.cleared = true;
            this.dialogOpen = false;
            this.PublishPrompt(false);
            ISignalBus bus = this.signalBus;
            bus.Publish(new RoomClearedSignal
            {
                RoomId = roomId,
            });
            return true;
        }

        private string ResolveRoomId()
        {
            var identity = this.GetComponentInParent<IRoomIdentity>();
            if (identity != null && !string.IsNullOrEmpty(identity.RoomId))
            {
                return identity.RoomId;
            }

            return null;
        }

        private void RefreshPlayerInRange()
        {
            this.playerInRange = false;
            if (this.triggerCollider == null)
            {
                return;
            }

            var box = this.triggerCollider as BoxCollider;
            int hitCount;
            if (box != null)
            {
                var worldCenter = this.transform.TransformPoint(box.center);
                var halfExtents = Vector3.Scale(box.size * 0.5f, this.transform.lossyScale);
                hitCount = Physics.OverlapBoxNonAlloc(
                    worldCenter,
                    halfExtents,
                    OverlapBuffer,
                    this.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }
            else
            {
                hitCount = Physics.OverlapSphereNonAlloc(
                    this.triggerCollider.bounds.center,
                    this.triggerCollider.bounds.extents.magnitude,
                    OverlapBuffer,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            for (var i = 0; i < hitCount; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit != null && this.IsPlayer(hit))
                {
                    this.playerInRange = true;
                    return;
                }
            }
        }

        private void PublishPrompt(bool visible)
        {
            if (visible == this.promptPublished && visible)
            {
                return;
            }

            if (!visible && !this.promptPublished)
            {
                return;
            }

            this.promptPublished = visible;
            ISignalBus bus = this.signalBus;
            bus?.Publish(new InteractPromptSignal
            {
                Source = this,
                Visible = visible,
                Label = this.promptLabel,
            });
        }

        private bool IsInputLocked()
        {
            return this.inputGate != null && this.inputGate.IsLocked;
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

            return other.GetComponentInParent<PlayerCharacterInput>() != null;
        }
    }
}
