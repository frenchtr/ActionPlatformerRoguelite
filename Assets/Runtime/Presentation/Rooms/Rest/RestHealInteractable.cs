using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;
using ManaModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Rest
{
    /// <summary>
    /// Rest object: while the player stands in the trigger, press Interact once per visit
    /// to restore 25% max HP and 100% mana.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RestHealInteractable : MonoBehaviour, IHealingSource, IManaRestoreSource
    {
        // Every loaded Rest used to share one static buffer. A later room's refresh
        // could overwrite it before this rest read the player back out, so the
        // interact press was consumed and nothing was restored.
        private readonly Collider[] overlapBuffer = new Collider[16];

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private string promptLabel = "Rest";

        private Collider triggerCollider;
        private bool playerInRange;
        private CharacterCommandSource playerSource;
        private HealthBehaviour playerHealth;
        private ManaBehaviour playerMana;
        private bool promptPublished;
        private bool spent;

        public bool IsSpent => this.spent;

        public bool CanAcceptInteract => this.playerInRange && !this.spent && !this.IsInputLocked();

        private void Awake()
        {
            this.triggerCollider = this.GetComponent<Collider>();
            if (this.triggerCollider != null)
            {
                this.triggerCollider.isTrigger = true;
            }
        }

        private void OnDisable()
        {
            this.playerInRange = false;
            this.playerSource = null;
            this.playerHealth = null;
            this.playerMana = null;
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
        }

        private void LateUpdate()
        {
            if (this.spent || this.IsInputLocked() || !this.playerInRange)
            {
                return;
            }

            if (this.playerSource == null || !this.playerSource.isActiveAndEnabled)
            {
                return;
            }

            var health = this.playerHealth != null ? this.playerHealth.Health : null;
            var mana = this.playerMana != null ? this.playerMana.Mana : null;
            if (health == null && mana == null)
            {
                return;
            }

            if (this.playerSource.TryTakeInteract())
            {
                this.TryRestore(health, mana);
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

        private void RefreshPlayerInRange()
        {
            this.playerInRange = false;
            this.playerSource = null;
            this.playerHealth = null;
            this.playerMana = null;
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
                    this.overlapBuffer,
                    this.transform.rotation,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }
            else
            {
                hitCount = Physics.OverlapSphereNonAlloc(
                    this.triggerCollider.bounds.center,
                    this.triggerCollider.bounds.extents.magnitude,
                    this.overlapBuffer,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            for (var i = 0; i < hitCount; i++)
            {
                var hit = this.overlapBuffer[i];
                this.overlapBuffer[i] = null;
                if (this.playerInRange || hit == null || !this.IsPlayer(hit))
                {
                    continue;
                }

                var source = FindActiveCommandSource(hit);
                if (source == null)
                {
                    continue;
                }

                this.playerInRange = true;
                this.playerSource = source;
                this.playerHealth = source.GetComponentInParent<HealthBehaviour>();
                this.playerMana = source.GetComponentInParent<ManaBehaviour>();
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

        private static CharacterCommandSource FindActiveCommandSource(Collider hit)
        {
            return CharacterCommandSource.FindActiveOn(hit);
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
