using System;
using PrimeTween;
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
        private static readonly Color IdlePedestalColor = new Color(0.25f, 0.55f, 0.85f, 1f);
        private static readonly Color SelectedPedestalColor = new Color(1f, 0.85f, 0.2f, 1f);

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private string playerTag = "Player";

        [SerializeField]
        private string promptPrefix = "Path:";

        [SerializeField]
        private TextMesh label;

        [SerializeField]
        private MeshRenderer pedestalRenderer;

        [SerializeField]
        private Light[] feedbackLights;

        [SerializeField]
        [Tooltip("Idle path-pad light intensity (lights stay enabled).")]
        private float idleLightIntensity = 0f;

        [SerializeField]
        [Tooltip("Selected / activated path-pad light intensity.")]
        private float selectedLightIntensity = 1.3f;

        [SerializeField]
        private TweenSettings lightIntensityTweenSettings = new(0.28f, Ease.OutCubic);

        private Collider triggerCollider;
        private InputAction interact;
        private bool playerInRange;
        private bool promptPublished;
        private bool locked;
        private bool selected;
        private Vector3 pedestalBaseScale = Vector3.one;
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

        public void SetPedestalRenderer(MeshRenderer renderer)
        {
            this.pedestalRenderer = renderer;
            if (renderer != null)
            {
                this.pedestalBaseScale = renderer.transform.localScale;
            }

            this.ApplySelectionVisual(animate: false);
        }

        /// <summary>
        /// Kitbash / art path: tween these lights between idle and selected intensity.
        /// Lights stay enabled; intensity is the selection cue.
        /// </summary>
        public void SetFeedbackLights(params Light[] lights)
        {
            this.feedbackLights = lights;
            if (lights != null)
            {
                for (var i = 0; i < lights.Length; i++)
                {
                    var light = lights[i];
                    if (light == null)
                    {
                        continue;
                    }

                    // Prefer authored intensity as the selected peak when above idle.
                    if (light.intensity > this.idleLightIntensity + 0.01f)
                    {
                        this.selectedLightIntensity = light.intensity;
                    }

                    light.enabled = true;
                }
            }

            this.ApplySelectionVisual(animate: false);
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

        public void SetHighlighted(bool highlighted)
        {
            this.selected = highlighted;
            this.ApplySelectionVisual(animate: true);
        }

        /// <summary>
        /// Audio via <see cref="InteractAcceptedSignal"/> + light / pedestal selection feedback.
        /// </summary>
        public void PlaySelectedFeedback()
        {
            this.SetHighlighted(true);
            ISignalBus bus = this.signalBus;
            bus?.Publish(new InteractAcceptedSignal { Source = this });
        }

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

            if (this.pedestalRenderer != null)
            {
                this.pedestalBaseScale = this.pedestalRenderer.transform.localScale;
            }

            this.CaptureSelectedIntensityFromLights();
            // Idle until branch controller highlights a path (lights stay on at idle intensity).
            this.ApplySelectionVisual(animate: false);
        }

        private void OnDisable()
        {
            this.interact = null;
            this.playerInRange = false;
            this.PublishPrompt(false);
            this.StopFeedbackLightTweens();
        }

        private void OnEnable()
        {
            this.BindInteractAction();
        }

        private void OnDestroy()
        {
            this.StopFeedbackLightTweens();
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

        private void ApplySelectionVisual(bool animate)
        {
            if (this.pedestalRenderer != null)
            {
                this.pedestalRenderer.material.color =
                    this.selected ? SelectedPedestalColor : IdlePedestalColor;
                this.pedestalRenderer.transform.localScale = this.selected
                    ? this.pedestalBaseScale * 1.15f
                    : this.pedestalBaseScale;
            }

            this.ApplyFeedbackLightIntensities(animate);
        }

        private void ApplyFeedbackLightIntensities(bool animate)
        {
            if (this.feedbackLights == null)
            {
                return;
            }

            var target = this.selected ? this.selectedLightIntensity : this.idleLightIntensity;
            var shouldAnimate = animate
                && UnityEngine.Application.isPlaying
                && this.lightIntensityTweenSettings.duration > 0f;

            for (var i = 0; i < this.feedbackLights.Length; i++)
            {
                var light = this.feedbackLights[i];
                if (light == null)
                {
                    continue;
                }

                light.enabled = true;
                Tween.StopAll(light);
                if (shouldAnimate)
                {
                    Tween.LightIntensity(light, target, this.lightIntensityTweenSettings);
                }
                else
                {
                    light.intensity = target;
                }
            }
        }

        private void CaptureSelectedIntensityFromLights()
        {
            if (this.feedbackLights == null)
            {
                return;
            }

            for (var i = 0; i < this.feedbackLights.Length; i++)
            {
                var light = this.feedbackLights[i];
                if (light == null)
                {
                    continue;
                }

                if (light.intensity > this.idleLightIntensity + 0.01f)
                {
                    this.selectedLightIntensity = light.intensity;
                }

                light.enabled = true;
            }
        }

        private void StopFeedbackLightTweens()
        {
            if (this.feedbackLights == null)
            {
                return;
            }

            for (var i = 0; i < this.feedbackLights.Length; i++)
            {
                var light = this.feedbackLights[i];
                if (light != null)
                {
                    Tween.StopAll(light);
                }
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
