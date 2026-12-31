using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Room;
using TravisRFrench.ActionPlatformerRoguelite.Content.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;
using TravisRFrench.ActionPlatformerRoguelite.Application.Event;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Event;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Event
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
        private RewardService rewardService;

        [SerializeField]
        private CompositeOfferingPool offeringPool;

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool dialogOpen;
        private bool choiceSpent;
        private bool cleared;
        private ConversationPlayer activeConversation;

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

            var playing = this.conversation;
            EventDialogTrade trade = default;
            if (this.swapService != null && this.swapService.TryPrepare(this.offeringPool))
            {
                trade = new EventDialogTrade(
                    this.swapService.Sacrifice != null ? this.swapService.Sacrifice.Icon : null,
                    this.swapService.Sacrifice != null ? this.swapService.Sacrifice.DisplayName : string.Empty,
                    this.swapService.Replacement != null ? this.swapService.Replacement.Icon : null,
                    this.swapService.Replacement != null ? this.swapService.Replacement.DisplayName : string.Empty,
                    BoonSwapChoices.Prompt);
            }
            else if (this.swapService != null)
            {
                if (this.emptyConversation != null)
                {
                    playing = this.emptyConversation;
                }
                else
                {
                    return false;
                }
            }

            IConversationDialog dialog = new UiConversationDialog(this.uiService, trade);
            if (trade.IsShown)
            {
                dialog = new FormattedConversationDialog(dialog, this.swapService.Format);
            }

            this.rewardService?.BindPool(this.offeringPool);
            var player = new ConversationPlayer();
            var started = player.TryStart(
                playing,
                dialog,
                this.OnConversationFinished);
            if (!started)
            {
                this.rewardService?.ClearPool(this.offeringPool);
                return false;
            }

            if (!player.IsRunning)
            {
                return true;
            }

            this.activeConversation = player;
            this.dialogOpen = true;
            this.PublishPrompt(false);
            ISignalBus acceptedBus = this.signalBus;
            acceptedBus?.Publish(new InteractAcceptedSignal { Source = this });
            return true;
        }

        private void OnConversationFinished()
        {
            this.rewardService?.ClearPool(this.offeringPool);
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
