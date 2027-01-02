using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities
{
    /// <summary>
    /// Skyfall visuals: the sliding landing mark, the expanding pulse sphere at impact,
    /// and a visual-only squash on the landing pose. Gameplay state stays on
    /// <see cref="SkyfallDelivery"/>.
    /// </summary>
    [DefaultExecutionOrder(250)]
    public sealed class SkyfallFeedbackEffect : MonoBehaviour, IAbilityEffect, IAbilityTickable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField]
        private Color markColor = new(0.45f, 0.8f, 1f, 0.9f);

        [SerializeField]
        private Color pulseColor = new(0.55f, 0.88f, 1f, 0.6f);

        [SerializeField]
        private float pulseDuration = 0.35f;

        [SerializeField]
        private float squashScaleY = 0.72f;

        [SerializeField]
        private float squashDuration = 0.18f;

        private SkyfallDelivery delivery;
        private GameObject mark;
        private Material markMaterial;
        private int lastImpactSerial;
        private Transform visualRoot;
        private Vector3 visualScale;
        private bool squashActive;
        private float squashElapsed;
        private Animator animator;

        public Color MarkColor
        {
            get => this.markColor;
            set => this.markColor = value;
        }

        public Color PulseColor
        {
            get => this.pulseColor;
            set => this.pulseColor = value;
        }

        public void Apply(AbilityContext context)
        {
            this.ResolveDelivery();
            if (this.delivery == null)
            {
                return;
            }

            this.lastImpactSerial = this.delivery.ImpactSerial;
            this.ResolveVisualRoot(context);
        }

        public void Tick(float deltaTime)
        {
            this.ResolveDelivery();
            if (this.delivery == null)
            {
                return;
            }

            if (!this.delivery.IsActive)
            {
                this.HideMark();
                this.RestoreSquash();
                return;
            }

            if (this.delivery.HasActiveMark)
            {
                this.EnsureMark();
                if (this.mark != null)
                {
                    this.mark.transform.position = this.delivery.MarkPosition + (Vector3.up * 0.04f);
                }
            }
            else
            {
                this.HideMark();
            }

            if (this.delivery.ImpactSerial != this.lastImpactSerial)
            {
                this.lastImpactSerial = this.delivery.ImpactSerial;
                this.PlayPulse(this.delivery.ImpactPosition, this.delivery.ResolvedImpactRadius);
                this.BeginSquash();
            }

            this.TickSquash(deltaTime);
            this.TickLandPose();
        }

        private void LateUpdate()
        {
            this.TickLandPose();
        }

        private void ResolveDelivery()
        {
            if (this.delivery == null)
            {
                this.delivery = this.GetComponent<SkyfallDelivery>();
            }
        }

        private void EnsureMark()
        {
            if (this.mark != null)
            {
                return;
            }

            this.mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            this.mark.name = "SkyfallLandingMark";
            Object.Destroy(this.mark.GetComponent<Collider>());
            var diameter = Mathf.Max(0.1f, this.delivery.ResolvedImpactRadius * 2f);
            this.mark.transform.localScale = new Vector3(diameter, 0.04f, diameter);
            this.mark.transform.position = this.delivery.MarkPosition + (Vector3.up * 0.04f);

            var meshRenderer = this.mark.GetComponent<MeshRenderer>();
            this.markMaterial = CreateMaterial(this.markColor);
            meshRenderer.sharedMaterial = this.markMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
        }

        private void HideMark()
        {
            if (this.mark == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(this.mark);
            }
            else
            {
                Object.DestroyImmediate(this.mark);
            }

            if (this.markMaterial != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Object.Destroy(this.markMaterial);
                }
                else
                {
                    Object.DestroyImmediate(this.markMaterial);
                }
            }

            this.mark = null;
            this.markMaterial = null;
        }

        private void PlayPulse(Vector3 center, float radius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SkyfallPulseSphere";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = center;
            go.transform.localScale = Vector3.one * 0.2f;

            var meshRenderer = go.GetComponent<MeshRenderer>();
            var material = CreateMaterial(this.pulseColor);
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            var targetScale = Vector3.one * Mathf.Max(0.1f, radius * 2f);
            var duration = Mathf.Max(0.05f, this.pulseDuration);
            Tween.Scale(go.transform, targetScale, duration, Ease.OutCubic)
                .OnComplete(() =>
                {
                    if (go != null)
                    {
                        Object.Destroy(go);
                    }

                    if (material != null)
                    {
                        Object.Destroy(material);
                    }
                });
            Tween.Custom(
                1f,
                0f,
                duration,
                alpha => ApplyAlpha(material, this.pulseColor, alpha),
                Ease.InQuad);
        }

        private void ResolveVisualRoot(AbilityContext context)
        {
            var owner = context?.Owner;
            if (owner == null && this.delivery != null)
            {
                owner = this.delivery.transform.parent != null
                    ? this.delivery.transform.parent.gameObject
                    : this.delivery.gameObject;
            }

            if (owner == null)
            {
                return;
            }

            var renderer = owner.GetComponentInChildren<Renderer>(true);
            this.visualRoot = renderer != null ? renderer.transform : null;
            this.animator = owner.GetComponent<Animator>()
                ?? owner.GetComponentInChildren<Animator>(true);
        }

        private void TickLandPose()
        {
            if (this.delivery != null && this.delivery.Phase == SkyfallPhase.Land)
            {
                this.HoldLandPose();
            }
        }

        private void HoldLandPose()
        {
            if (this.animator == null)
            {
                var owner = this.transform.parent != null ? this.transform.parent.gameObject : this.gameObject;
                this.animator = owner.GetComponent<Animator>()
                    ?? owner.GetComponentInChildren<Animator>(true);
            }

            if (this.animator == null)
            {
                return;
            }

            this.animator.SetFloat(CharacterAnimationParameters.GroundedWeight, 0f);
            this.animator.SetFloat(CharacterAnimationParameters.AirborneWeight, 1f);
            this.animator.SetFloat(CharacterAnimationParameters.LocomotionWeight, 0f);
            this.animator.SetFloat(CharacterAnimationParameters.VerticalSpeed, CharacterAnimationPose.FallSpeed);
            this.animator.SetBool(CharacterAnimationParameters.IsGrounded, false);
        }

        private void BeginSquash()
        {
            if (this.visualRoot == null || this.squashDuration <= 0f)
            {
                return;
            }

            this.visualScale = this.visualRoot.localScale;
            this.squashElapsed = 0f;
            this.squashActive = true;
        }

        private void TickSquash(float deltaTime)
        {
            if (!this.squashActive || this.visualRoot == null)
            {
                return;
            }

            this.squashElapsed += Mathf.Max(0f, deltaTime);
            var progress = Mathf.Clamp01(this.squashElapsed / Mathf.Max(0.01f, this.squashDuration));
            var eased = Mathf.SmoothStep(this.squashScaleY, 1f, progress);
            var scale = this.visualScale;
            scale.y = this.visualScale.y * eased;
            this.visualRoot.localScale = scale;
            if (progress >= 1f)
            {
                this.RestoreSquash();
            }
        }

        private void RestoreSquash()
        {
            if (!this.squashActive)
            {
                return;
            }

            if (this.visualRoot != null)
            {
                this.visualRoot.localScale = this.visualScale;
            }

            this.squashActive = false;
        }

        private void OnDisable()
        {
            this.HideMark();
            this.RestoreSquash();
        }

        private static void ApplyAlpha(Material material, Color color, float alpha)
        {
            if (material == null)
            {
                return;
            }

            var tinted = color;
            tinted.a = Mathf.Clamp01(alpha);
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, tinted);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, tinted);
            }

            material.color = tinted;
        }

        private static Material CreateMaterial(Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }

            var material = new Material(shader);
            var opaque = color;
            opaque.a = 1f;
            if (material.HasProperty(BaseColorId))
            {
                material.SetColor(BaseColorId, opaque);
            }

            if (material.HasProperty(ColorId))
            {
                material.SetColor(ColorId, opaque);
            }

            material.color = opaque;
            return material;
        }
    }
}
