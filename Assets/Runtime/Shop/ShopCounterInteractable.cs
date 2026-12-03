using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop
{
    /// <summary>
    /// Shop counter: while the player stands in the trigger, press Interact (E) to open the shop overlay.
    /// Prompt text is published to the HUD InteractPrompt via the signal bus.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ShopCounterInteractable : MonoBehaviour
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private UIRoot uiRoot;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        [Tooltip("Ledger key for this shop. When empty, uses the parent Room.RoomId.")]
        private string shopId;

        [SerializeField]
        private string promptLabel = "[E] Shop";

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;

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
            if (this.IsInputLocked())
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
                this.TryOpenShop();
            }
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

        private void TryOpenShop()
        {
            if (this.IsInputLocked())
            {
                return;
            }

            var service = this.ResolveUiService();
            if (service != null && service.PushShop(this.ResolveShopId()))
            {
                this.PublishPrompt(false);
                return;
            }

            var root = this.ResolveUiRoot();
            if (root != null && root.PushShop(this.ResolveShopId()))
            {
                this.PublishPrompt(false);
                return;
            }

            Debug.LogWarning("[ShopCounterInteractable] UIService/UIRoot missing; cannot open shop.", this);
        }

        private IUIService ResolveUiService()
        {
            if (this.uiService != null)
            {
                return this.uiService;
            }

            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                this.uiService = context.UIService as UIService;
                return context.UIService;
            }

            return null;
        }

        private UIRoot ResolveUiRoot()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot;
            }

            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                this.uiRoot = context.UIRoot;
            }

            return this.uiRoot;
        }

        private string ResolveShopId()
        {
            if (!string.IsNullOrEmpty(this.shopId))
            {
                return this.shopId;
            }

            var identity = this.GetComponentInParent<Rooms.IRoomIdentity>();
            if (identity != null && !string.IsNullOrEmpty(identity.RoomId))
            {
                return identity.RoomId;
            }

            return "Shop";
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
