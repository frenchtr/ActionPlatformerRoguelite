using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs.EventDialog;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Events
{
    /// <summary>
    /// Event NPC. While the player stands in the trigger, press Interact to play a conversation.
    /// Invokes in that conversation request grants from Rewards. When the conversation ends, the room clears once.
    /// The NPC cannot be used again. It binds the room pool for Rewards and does not grant.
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
        private ConversationAsset conversation;

        [SerializeField]
        private ConversationAsset emptyConversation;

        [SerializeField]
        private BoonSwapService swapService;

        [SerializeField]
        private CompositeOfferingPool offeringPool;

        private IEvents events;

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool dialogOpen;
        private bool choiceSpent;
        private bool cleared;
        private ConversationPlayer activeConversation;

        public bool IsCleared => this.cleared;

        public void BindEvents(IEvents events)
        {
            this.events = events;
        }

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
        /// Plays the conversation. The room stays sealed until it ends, which calls <see cref="TryClear"/>.
        /// </summary>
        public bool TryOpenDialog()
        {
            if (this.IsUnavailable())
            {
                return false;
            }

            if (this.uiService == null || this.conversation == null)
            {
                return false;
            }

            this.events ??= new EventsService(RewardsAccess.Current, this.uiService);

            var identity = this.GetComponentInParent<IRoomIdentity>();
            var started = this.events.TryStart(
                identity,
                this.conversation,
                this.emptyConversation,
                this.offeringPool,
                this.swapService,
                this.OnConversationFinished);
            if (!started)
            {
                return false;
            }

            var dialogs = this.events as EventsService;
            if (dialogs == null || dialogs.Dialogs == null || !dialogs.Dialogs.IsPlaying)
            {
                return true;
            }

            this.activeConversation = (dialogs.Dialogs as DialogsPlayer)?.Active;
            this.dialogOpen = true;
            this.PublishPrompt(false);
            ISignalBus acceptedBus = this.signalBus;
            acceptedBus?.Publish(new InteractAcceptedSignal { Source = this });
            return true;
        }

        private void OnConversationFinished()
        {
            this.dialogOpen = false;
            this.activeConversation = null;
            if (this.choiceSpent)
            {
                return;
            }

            this.choiceSpent = true;
            this.TryClear();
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
            var outcome = RoomClearOutcomes.For(RoomClearKind.Event);
            ISignalBus bus = this.signalBus;
            bus.Publish(new RoomClearedSignal
            {
                RoomId = roomId,
                GrantFlatGold = outcome.GrantsFlatGold,
                SuppressGoldReward = outcome.SuppressGoldReward,
                SuppressClearFanfare = outcome.SuppressClearFanfare,
                HoldExit = outcome.HoldExit,
                Outcome = outcome,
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
