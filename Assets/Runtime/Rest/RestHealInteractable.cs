using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;
using ManaModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest
{
    /// <summary>
    /// Rest object: while the player stands in the trigger, press Interact once per visit
    /// to restore 25% max HP and 100% mana.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RestHealInteractable : MonoBehaviour, IHealingSource, IManaRestoreSource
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
                this.TryRestoreFromOverlap();
            }
        }

        /// <summary>
        /// Applies the Rest restore to health and mana when this visit is still available.
        /// </summary>
        public bool TryRestore(HealthModel health, ManaModel mana)
        {
            if (this.spent || (health == null && mana == null))
            {
                return false;
            }

            var applied = false;

            if (health != null)
            {
                var healAmount = RestHeal.HealthAmountForMaximum(health.Maximum.Value);
                if (healAmount > 0f)
                {
                    health.Heal(this, healAmount);
                    applied = true;
                }
            }

            if (mana != null)
            {
                var restoreAmount = RestHeal.ManaAmountForMaximum(mana.Maximum.Value);
                if (restoreAmount > 0f)
                {
                    mana.Restore(this, restoreAmount);
                    applied = true;
                }
            }

            if (!applied)
            {
                return false;
            }

            this.spent = true;
            this.PublishPrompt(false);
            ISignalBus acceptedBus = this.signalBus;
            acceptedBus?.Publish(new InteractAcceptedSignal { Source = this });
            return true;
        }

        /// <summary>
        /// Health-only entry used by older call sites / tests. Prefer <see cref="TryRestore"/>.
        /// </summary>
        public bool TryHeal(HealthModel health)
        {
            return this.TryRestore(health, mana: null);
        }

        private void TryRestoreFromOverlap()
        {
            if (this.spent || this.IsInputLocked() || !this.playerInRange)
            {
                return;
            }

            HealthBehaviour healthBehaviour = null;
            ManaBehaviour manaBehaviour = null;
            for (var i = 0; i < OverlapBuffer.Length; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit == null || !this.IsPlayer(hit))
                {
                    continue;
                }

                healthBehaviour ??= hit.GetComponentInParent<HealthBehaviour>();
                manaBehaviour ??= hit.GetComponentInParent<ManaBehaviour>();
                if (healthBehaviour != null && manaBehaviour != null)
                {
                    break;
                }
            }

            this.TryRestore(healthBehaviour?.Health, manaBehaviour?.Mana);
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
