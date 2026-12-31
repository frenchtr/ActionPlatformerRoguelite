using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Hub
{
    /// <summary>
    /// Hub ability counter: while the player stands in the trigger, press Interact to open signature abilities.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HubSignatureAbilityInteractable : MonoBehaviour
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
        private string promptLabel = "Abilities";

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool chromeAvailable = true;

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
            if (this.actions != null)
            {
                var map = this.actions.FindActionMap("Player", throwIfNotFound: false);
                this.interact = map?.FindAction("Interact", throwIfNotFound: false);
                this.interact?.Enable();
            }

            ISignalBus bus = this.signalBus;
            bus?.Subscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeChanged);
        }

        private void OnDisable()
        {
            ISignalBus bus = this.signalBus;
            bus?.Unsubscribe<HubChromeAvailabilityChangedSignal>(this.OnHubChromeChanged);

            this.interact = null;
            this.playerInRange = false;
            this.PublishPrompt(false);
        }

        private void Update()
        {
            if (!this.chromeAvailable || this.IsInputLocked())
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
                this.TryOpenSignatureAbilities();
            }
        }

        private void OnHubChromeChanged(HubChromeAvailabilityChangedSignal signal)
        {
            this.chromeAvailable = signal.IsAvailable;
            if (!signal.IsAvailable)
            {
                this.PublishPrompt(false);
                this.uiService?.HideSignatureAbilities();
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

        private void TryOpenSignatureAbilities()
        {
            if (!this.chromeAvailable || this.IsInputLocked())
            {
                return;
            }

            if (this.uiService != null && this.uiService.ShowSignatureAbilities())
            {
                ISignalBus acceptedBus = this.signalBus;
                acceptedBus?.Publish(new InteractAcceptedSignal { Source = this });
                this.PublishPrompt(false);
                return;
            }

            Debug.LogWarning(
                "[HubSignatureAbilityInteractable] UIService missing or unbound; cannot open signature abilities.",
                this);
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
