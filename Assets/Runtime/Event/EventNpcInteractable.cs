using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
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
    /// Each option grants one offering of a different kind, the same way a room reward does,
    /// then the room clears once. The NPC cannot be used again.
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
        private string promptLabel = "Talk";

        [SerializeField]
        private string npcLine = LanternKeeperChoices.Line;

        [SerializeField]
        private string optionGrudge = LanternKeeperChoices.Grudge;

        [SerializeField]
        private string optionWound = LanternKeeperChoices.Wound;

        [SerializeField]
        private string optionNothing = LanternKeeperChoices.Nothing;

        [SerializeField]
        private string replyGrudge = LanternKeeperChoices.GrudgeReply;

        [SerializeField]
        private string replyWound = LanternKeeperChoices.WoundReply;

        [SerializeField]
        private string replyNothing = LanternKeeperChoices.NothingReply;

        [SerializeField]
        private CompositeOfferingPool offeringPool;

        [SerializeField]
        private ScriptablePlayerService playerService;

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool dialogOpen;
        private bool choiceSpent;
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
            if (this.IsUnavailable())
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
        /// Opens the dialog overlay. The room stays sealed until the player confirms a choice,
        /// which grants the offering and calls <see cref="TryClear"/>.
        /// </summary>
        public bool TryOpenDialog()
        {
            if (this.IsUnavailable())
            {
                return false;
            }

            if (this.uiService == null
                || !this.uiService.PushEventDialog(
                    this.npcLine,
                    this.optionGrudge,
                    this.optionWound,
                    this.optionNothing,
                    this.OnDialogChosen,
                    new[]
                    {
                        ReplyOrDefault(this.replyGrudge, LanternKeeperChoices.GrudgeReply),
                        ReplyOrDefault(this.replyWound, LanternKeeperChoices.WoundReply),
                        ReplyOrDefault(this.replyNothing, LanternKeeperChoices.NothingReply),
                    }))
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
            this.dialogOpen = false;
            if (optionIndex < 0 || this.choiceSpent)
            {
                return;
            }

            this.choiceSpent = true;
            this.TryGrant(optionIndex);
            this.TryClear();
        }

        /// <summary>
        /// Draws one offering of the chosen kind from the room-reward pool and applies it
        /// the same way a room-reward pick does. A miss still leaves the choice spent.
        /// </summary>
        private bool TryGrant(int optionIndex)
        {
            if (!LanternKeeperChoices.TryGetKind(optionIndex, out var kind))
            {
                return false;
            }

            if (this.offeringPool == null || this.signalBus == null)
            {
                return false;
            }

            var host = this.ResolveHost();
            var offering = this.offeringPool.DrawOfKind(kind, host);
            if (offering == null)
            {
                Debug.LogWarning($"[EventNpc] No {kind} offering could be drawn.", this);
                return false;
            }

            OfferingGrant.ApplyAsRoomReward(offering, host, this.signalBus);
            return true;
        }

        private IOfferingHost ResolveHost()
        {
            var bound = this.playerService?.Player?.OfferingHost;
            if (bound != null)
            {
                return bound;
            }

            return Object.FindFirstObjectByType<OfferingHostBehaviour>();
        }

        private static string ReplyOrDefault(string serialized, string fallback)
        {
            return string.IsNullOrWhiteSpace(serialized) ? fallback : serialized;
        }

        private bool IsUnavailable()
        {
            return this.choiceSpent || this.cleared || this.dialogOpen || this.IsInputLocked();
        }

        /// <summary>
        /// Publishes one <see cref="RoomClearedSignal"/> for the parent room, the same
        /// clear combat rooms publish, so the banner and stinger run. Event clears
        /// opt into the flat gold purse; combat gold is paid per kill.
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
                GrantFlatGold = true,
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
