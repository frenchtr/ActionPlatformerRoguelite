using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Crossroads
{
    /// <summary>
    /// Floor-plane Crossroads destination: Interact selects this room-type path option.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class CrossroadsDestinationInteractable : MonoBehaviour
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
        private string promptPrefix = "[E] Path:";

        [SerializeField]
        private TextMesh label;

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool locked;
        private RoomType roomType;
        private string candidateId;
        private string displayName;

        public RoomType RoomType => this.roomType;

        public string CandidateId => this.candidateId;

        public event Action<CrossroadsDestinationInteractable> Selected;

        public void Wire(
            InputActionAsset inputActions,
            ScriptableSignalBus bus,
            GameplayInputGate gate)
        {
            this.actions = inputActions;
            this.signalBus = bus;
            this.inputGate = gate;
            // AddComponent enables the behaviour before Wire runs — bind Interact here too.
            this.BindInteractAction();
        }

        public void SetLabel(TextMesh mesh)
        {
            this.label = mesh;
            if (this.label != null && !string.IsNullOrEmpty(this.displayName))
            {
                this.label.text = this.displayName;
            }
        }

        public void Configure(string id, RoomType type, string sceneLabel)
        {
            this.candidateId = id;
            this.roomType = type;
            this.displayName = type.ToString();
            if (this.label != null)
            {
                this.label.text = this.displayName;
            }

            _ = sceneLabel;

            // Prompt may already be visible from an early overlap — refresh the room-type label.
            if (this.promptPublished && this.playerInRange && !this.locked)
            {
                this.ForcePublishPrompt(visible: true);
            }
        }

        public bool IsConfigured => !string.IsNullOrEmpty(this.displayName);

        public void SetLocked(bool value)
        {
            this.locked = value;
            if (value)
            {
                this.PublishPrompt(false);
            }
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
            this.BindInteractAction();
        }

        private void OnDisable()
        {
            this.interact = null;
            this.playerInRange = false;
            this.PublishPrompt(false);
        }

        private void BindInteractAction()
        {
            if (this.actions == null)
            {
                this.interact = null;
                return;
            }

            var map = this.actions.FindActionMap("Player", throwIfNotFound: false);
            this.interact = map?.FindAction("Interact", throwIfNotFound: false);
            this.interact?.Enable();
        }

        private void Update()
        {
            if (this.locked || this.IsInputLocked() || !this.IsConfigured)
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
                this.Selected?.Invoke(this);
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
                hitCount = Physics.OverlapBoxNonAlloc(
                    this.triggerCollider.bounds.center,
                    this.triggerCollider.bounds.extents,
                    OverlapBuffer,
                    Quaternion.identity,
                    ~0,
                    QueryTriggerInteraction.Collide);
            }

            for (var i = 0; i < hitCount; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                if ((!string.IsNullOrEmpty(this.playerTag)
                     && (hit.CompareTag(this.playerTag) || hit.transform.root.CompareTag(this.playerTag)))
                    || hit.GetComponentInParent<PlayerCharacterInput>() != null)
                {
                    this.playerInRange = true;
                    return;
                }
            }
        }

        private bool IsInputLocked()
        {
            return this.inputGate != null && this.inputGate.IsLocked;
        }

        private void PublishPrompt(bool visible)
        {
            if (visible == this.promptPublished)
            {
                return;
            }

            this.ForcePublishPrompt(visible);
        }

        private void ForcePublishPrompt(bool visible)
        {
            this.promptPublished = visible;
            ISignalBus bus = this.signalBus;
            bus?.Publish(
                new InteractPromptSignal
                {
                    Source = this,
                    Visible = visible,
                    Label = visible ? $"{this.promptPrefix} {this.displayName}" : string.Empty,
                });
        }
    }
}
