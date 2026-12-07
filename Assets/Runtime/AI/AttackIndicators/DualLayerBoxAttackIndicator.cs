using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// Atomic dual-layer AABB attack indicator: translucent outer (where) + growing inner (when).
    /// A top-edge timer band shows the shared parry / timed-block window in real time.
    /// Plain C# — owns its own cube hierarchy under a parent transform.
    /// </summary>
    public sealed class DualLayerBoxAttackIndicator
    {
        private const string OuterName = "AttackIndicatorOuter";
        private const string InnerName = "AttackIndicatorInner";
        private const string WindupName = "DefenseTimerWindup";
        private const string WindowName = "DefenseTimerWindow";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Transform parent;
        private readonly Material sharedMaterial;
        private AttackIndicatorPresentationSettings settings;
        private readonly MaterialPropertyBlock propertyBlock = new();

        private Transform outer;
        private Renderer outerRenderer;
        private Transform inner;
        private Renderer innerRenderer;
        private Transform windup;
        private Renderer windupRenderer;
        private Transform windowBand;
        private Renderer windowRenderer;
        private Tween progressTween;
        private Tween clockTween;
        private Tween flashTween;
        private Tween defenseTween;
        private Color baseColor;
        private AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center;
        private float progress;
        private float linearProgress;
        private float windowLinearStart = 1f;
        private float defenseBlend;
        private bool isShowing;
        private bool hasDefenseWindow;
        private bool defenseOpen;

        public DualLayerBoxAttackIndicator(
            Transform parent,
            Material sharedMaterial,
            AttackIndicatorPresentationSettings settings)
        {
            this.parent = parent;
            this.sharedMaterial = sharedMaterial;
            this.settings = settings;
            this.EnsureHierarchy();
            this.Hide();
        }

        public bool IsShowing => this.isShowing;

        public float Progress => this.progress;

        public void SetSettings(AttackIndicatorPresentationSettings value) => this.settings = value;

        public void Show(
            Vector3 worldCenter,
            Vector3 size,
            Color color,
            float telegraphDuration,
            AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center,
            float defenseWindowDuration = 0f)
        {
            this.EnsureHierarchy();
            if (this.outer == null)
            {
                return;
            }

            var wasShowing = this.isShowing;
            this.baseColor = color;
            this.origin = origin;
            this.CaptureDefenseWindow(telegraphDuration, defenseWindowDuration);
            this.outer.gameObject.SetActive(true);
            if (this.inner != null)
            {
                this.inner.gameObject.SetActive(true);
            }

            this.ApplyLayout(worldCenter, size);
            this.isShowing = true;

            if (!wasShowing)
            {
                this.StopAllTweens();
                this.progress = 0f;
                this.linearProgress = 0f;
                this.ResetDefenseBlendForFreshShow();
                this.ApplyProgressVisuals();
                this.ApplyBand();
                this.StartTelegraphTweens(Mathf.Max(0.01f, telegraphDuration));
            }
            else
            {
                if (!this.hasDefenseWindow)
                {
                    this.defenseOpen = false;
                    this.defenseBlend = 0f;
                    this.StopDefenseTween();
                }

                this.ApplyProgressVisuals();
                this.ApplyBand();
            }
        }

        /// <summary>
        /// Shows the outer hitbox only. No inner fill and no defense timer, so a path preview
        /// does not read as an imminent impact or a parry window.
        /// </summary>
        public void ShowOuterPreview(Vector3 worldCenter, Vector3 size, Color color)
        {
            this.EnsureHierarchy();
            if (this.outer == null)
            {
                return;
            }

            this.StopAllTweens();
            this.baseColor = color;
            this.progress = 0f;
            this.isShowing = true;
            this.hasDefenseWindow = false;
            this.defenseOpen = false;
            this.defenseBlend = 0f;
            this.linearProgress = 0f;
            this.windowLinearStart = 1f;
            this.outer.gameObject.SetActive(true);
            if (this.inner != null)
            {
                this.inner.gameObject.SetActive(false);
            }

            this.HideBand();
            this.ApplyLayout(worldCenter, size);
            this.ApplyColorTo(this.outerRenderer, WithAlpha(color, this.settings.OuterAlpha));
        }

        public void UpdateLayout(Vector3 worldCenter, Vector3 size)
        {
            if (!this.isShowing || this.outer == null)
            {
                return;
            }

            this.ApplyLayout(worldCenter, size);
            this.ApplyProgressVisuals();
            this.ApplyBand();
        }

        public void MoveTo(Vector3 worldCenter)
        {
            if (!this.isShowing || this.outer == null)
            {
                return;
            }

            this.outer.position = worldCenter;
        }

        /// <summary>
        /// Scheduler-driven. True while the pre-impact defense window is open.
        /// A short color shift runs only on the opening edge.
        /// </summary>
        public void SetDefenseWindowOpen(bool open)
        {
            if (!this.hasDefenseWindow || !this.isShowing || this.defenseOpen == open)
            {
                return;
            }

            this.defenseOpen = open;
            this.StopDefenseTween();
            if (!open)
            {
                this.defenseBlend = 0f;
                this.ApplyProgressVisuals();
                return;
            }

            var duration = Mathf.Max(0f, this.settings.DefenseColorShiftDuration);
            if (duration <= 0f || this.defenseBlend >= 1f)
            {
                this.defenseBlend = 1f;
                this.ApplyProgressVisuals();
                return;
            }

            this.defenseTween = Tween.Custom(
                this,
                this.defenseBlend,
                1f,
                duration,
                static (target, value) =>
                {
                    target.defenseBlend = value;
                    target.ApplyProgressVisuals();
                },
                Ease.OutQuad);
        }

        public void HoldAtFullSize()
        {
            if (!this.isShowing)
            {
                return;
            }

            this.StopTelegraphTweens();
            this.StopDefenseTween();
            this.progress = 1f;
            this.linearProgress = 1f;
            this.hasDefenseWindow = false;
            this.defenseOpen = false;
            this.defenseBlend = 0f;
            this.HideBand();
            this.ApplyProgressVisuals();
        }

        public void PlayImpactAndHide()
        {
            if (!this.isShowing)
            {
                this.Hide();
                return;
            }

            this.StopTelegraphTweens();
            this.StopDefenseTween();
            this.HideBand();
            this.progress = 1f;
            this.linearProgress = 1f;
            this.defenseBlend = 0f;
            this.defenseOpen = false;
            this.ApplyProgressVisuals();

            if (this.settings.ImpactFlashDuration <= 0f)
            {
                this.Hide();
                return;
            }

            this.StopFlashTween();
            this.flashTween = Tween.Custom(
                this,
                0f,
                1f,
                this.settings.ImpactFlashDuration,
                static (target, t) =>
                {
                    var flashed = Color.Lerp(target.baseColor, target.settings.ImpactFlashColor, t);
                    target.ApplyFlashColors(flashed);
                },
                Ease.OutQuad)
                .OnComplete(this, static target => target.Hide());
        }

        public void Hide()
        {
            this.StopAllTweens();
            this.progress = 0f;
            this.linearProgress = 0f;
            this.defenseBlend = 0f;
            this.defenseOpen = false;
            this.hasDefenseWindow = false;
            this.windowLinearStart = 1f;
            this.isShowing = false;
            this.HideBand();
            if (this.outer != null)
            {
                this.outer.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            this.Hide();
            if (this.outer != null)
            {
                DestroyObject(this.outer.gameObject);
                this.outer = null;
                this.outerRenderer = null;
                this.inner = null;
                this.innerRenderer = null;
            }

            this.windup = null;
            this.windupRenderer = null;
            this.windowBand = null;
            this.windowRenderer = null;
        }

        private void CaptureDefenseWindow(float telegraphDuration, float defenseWindowDuration)
        {
            this.hasDefenseWindow = DefenseWindowMark.TryGetLinearStart(
                telegraphDuration,
                defenseWindowDuration,
                out this.windowLinearStart);
        }

        private void ResetDefenseBlendForFreshShow()
        {
            this.defenseOpen = this.hasDefenseWindow && this.windowLinearStart <= 0f;
            this.defenseBlend = this.defenseOpen ? 1f : 0f;
        }

        private void EnsureHierarchy()
        {
            if (this.outer != null || this.parent == null)
            {
                return;
            }

            var outerGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            outerGo.name = OuterName;
            DestroyCollider(outerGo);
            outerGo.transform.SetParent(this.parent, false);
            this.outer = outerGo.transform;
            this.outerRenderer = outerGo.GetComponent<Renderer>();
            if (this.outerRenderer != null && this.sharedMaterial != null)
            {
                this.outerRenderer.sharedMaterial = this.sharedMaterial;
            }

            var innerGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            innerGo.name = InnerName;
            DestroyCollider(innerGo);
            innerGo.transform.SetParent(this.outer, false);
            innerGo.transform.localRotation = Quaternion.identity;
            AttackIndicatorGrowth.Evaluate(
                AttackIndicatorOrigin.Center,
                0f,
                this.settings.InnerStartScale,
                out var startScale,
                out var startPosition);
            innerGo.transform.localScale = startScale;
            innerGo.transform.localPosition = startPosition;
            this.inner = innerGo.transform;
            this.innerRenderer = innerGo.GetComponent<Renderer>();
            if (this.innerRenderer != null && this.sharedMaterial != null)
            {
                this.innerRenderer.sharedMaterial = this.sharedMaterial;
            }
        }

        private void ApplyLayout(Vector3 worldCenter, Vector3 size)
        {
            this.outer.position = worldCenter;
            this.outer.localScale = ParentCompensated(this.outer, size);
        }

        private static Vector3 ParentCompensated(Transform target, Vector3 worldSize)
        {
            var parent = target.parent;
            if (parent == null)
            {
                return worldSize;
            }

            var parentScale = parent.lossyScale;
            return new Vector3(
                worldSize.x / Mathf.Max(0.0001f, Mathf.Abs(parentScale.x)),
                worldSize.y / Mathf.Max(0.0001f, Mathf.Abs(parentScale.y)),
                worldSize.z / Mathf.Max(0.0001f, Mathf.Abs(parentScale.z)));
        }

        private void StartTelegraphTweens(float duration)
        {
            this.progressTween = Tween.Custom(
                this,
                0f,
                1f,
                duration,
                static (target, value) =>
                {
                    target.progress = value;
                    target.ApplyProgressVisuals();
                },
                Ease.InCubic);
            this.clockTween = Tween.Custom(
                this,
                0f,
                1f,
                duration,
                static (target, value) =>
                {
                    target.linearProgress = value;
                    target.ApplyBand();
                },
                Ease.Linear);
        }

        private void ApplyProgressVisuals()
        {
            if (this.inner != null)
            {
                AttackIndicatorGrowth.Evaluate(
                    this.origin,
                    this.progress,
                    this.settings.InnerStartScale,
                    out var localScale,
                    out var localPosition);
                this.inner.localScale = localScale;
                this.inner.localPosition = localPosition;
            }

            this.ApplyRestingColors();
        }

        private void ApplyRestingColors()
        {
            this.ApplyColorTo(this.outerRenderer, WithAlpha(this.baseColor, this.settings.OuterAlpha));
            var defense = this.settings.ResolvedDefenseWindowColor;
            var inner = Color.Lerp(this.baseColor, defense, this.defenseBlend);
            var innerAlpha = Mathf.Lerp(this.settings.InnerAlpha, 1f, this.defenseBlend);
            this.ApplyColorTo(this.innerRenderer, WithAlpha(inner, innerAlpha));
        }

        private void ApplyFlashColors(Color color)
        {
            this.ApplyColorTo(this.outerRenderer, WithAlpha(color, this.settings.OuterAlpha));
            this.ApplyColorTo(this.innerRenderer, WithAlpha(color, this.settings.InnerAlpha));
        }

        private void ApplyBand()
        {
            if (!this.hasDefenseWindow || this.outer == null)
            {
                this.HideBand();
                return;
            }

            this.EnsureBand();
            var band = DefenseWindowMark.Evaluate(
                this.linearProgress,
                this.windowLinearStart,
                this.settings.ResolvedDefenseBandThickness,
                this.outer.lossyScale.y);
            this.ApplySegment(
                this.windup,
                this.windupRenderer,
                band.HasWindup,
                band.Windup,
                WithAlpha(this.baseColor, 1f));
            this.ApplySegment(
                this.windowBand,
                this.windowRenderer,
                true,
                band.Window,
                this.settings.ResolvedDefenseWindowColor);
        }

        private void ApplySegment(
            Transform segment,
            Renderer renderer,
            bool visible,
            DefenseTimerSegment pose,
            Color color)
        {
            if (segment == null)
            {
                return;
            }

            segment.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            segment.localPosition = pose.LocalPosition;
            segment.localScale = pose.LocalScale;
            segment.localRotation = Quaternion.identity;
            this.ApplyColorTo(renderer, color);
        }

        private void EnsureBand()
        {
            if (this.outer == null || this.windup != null)
            {
                return;
            }

            this.windup = this.CreateBandPiece(WindupName, out this.windupRenderer);
            this.windowBand = this.CreateBandPiece(WindowName, out this.windowRenderer);
        }

        private Transform CreateBandPiece(string name, out Renderer renderer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            DestroyCollider(go);
            go.transform.SetParent(this.outer, false);
            go.transform.localRotation = Quaternion.identity;
            renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                if (this.sharedMaterial != null)
                {
                    renderer.sharedMaterial = this.sharedMaterial;
                }

                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go.transform;
        }

        private void HideBand()
        {
            if (this.windup != null)
            {
                this.windup.gameObject.SetActive(false);
            }

            if (this.windowBand != null)
            {
                this.windowBand.gameObject.SetActive(false);
            }
        }

        private void ApplyColorTo(Renderer target, Color color)
        {
            if (target == null)
            {
                return;
            }

            target.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            target.SetPropertyBlock(this.propertyBlock);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                DestroyObject(col);
            }
        }

        private static void DestroyObject(UnityEngine.Object target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(target);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private void StopAllTweens()
        {
            this.StopTelegraphTweens();
            this.StopFlashTween();
            this.StopDefenseTween();
        }

        private void StopTelegraphTweens()
        {
            if (this.progressTween.isAlive)
            {
                this.progressTween.Stop();
            }

            if (this.clockTween.isAlive)
            {
                this.clockTween.Stop();
            }
        }

        private void StopFlashTween()
        {
            if (this.flashTween.isAlive)
            {
                this.flashTween.Stop();
            }
        }

        private void StopDefenseTween()
        {
            if (this.defenseTween.isAlive)
            {
                this.defenseTween.Stop();
            }
        }
    }
}
