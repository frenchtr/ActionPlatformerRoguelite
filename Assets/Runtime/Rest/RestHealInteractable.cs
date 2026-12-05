using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest
{
    /// <summary>
    /// Rest object: while the player stands in the trigger, press Interact to heal once per visit.
    /// Prompt text is published to the HUD InteractPrompt via the signal bus.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RestHealInteractable : MonoBehaviour, IHealingSource
    {
        private static readonly Collider[] OverlapBuffer = new Collider[16];

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private string promptLabel = "[E] Rest";

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool spent;

        public bool IsSpent => this.spent;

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
            if (this.spent || this.IsInputLocked())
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
                this.TryHeal();
            }
        }

        /// <summary>
        /// Applies the Rest heal to <paramref name="health"/> when this visit is still available.
        /// </summary>
        public bool TryHeal(HealthModel health)
        {
            if (this.spent || health == null)
            {
                return false;
            }

            var amount = RestHeal.AmountForMaximum(health.Maximum.Value);
            if (amount <= 0f)
            {
                return false;
            }

            health.Heal(this, amount);
            this.spent = true;
            this.PublishPrompt(false);
            return true;
        }

        private void TryHeal()
        {
            if (this.spent || this.IsInputLocked() || !this.playerInRange)
            {
                return;
            }

            var healthBehaviour = this.FindPlayerHealthInRange();
            if (healthBehaviour?.Health == null)
            {
                return;
            }

            this.TryHeal(healthBehaviour.Health);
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

        private HealthBehaviour FindPlayerHealthInRange()
        {
            for (var i = 0; i < OverlapBuffer.Length; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit == null || !this.IsPlayer(hit))
                {
                    continue;
                }

                var health = hit.GetComponentInParent<HealthBehaviour>();
                if (health != null)
                {
                    return health;
                }
            }

            return null;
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
