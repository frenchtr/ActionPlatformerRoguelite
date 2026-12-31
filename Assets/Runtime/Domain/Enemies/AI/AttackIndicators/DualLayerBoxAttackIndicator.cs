using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators
{
    /// <summary>
    /// Atomic dual-layer AABB attack indicator: translucent outer (where) + growing inner (when).
    /// Plain C# — owns its own cube hierarchy under a parent transform.
    /// </summary>
    public sealed class DualLayerBoxAttackIndicator
    {
        private const string OuterName = "AttackIndicatorOuter";
        private const string InnerName = "AttackIndicatorInner";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Transform parent;
        private readonly Material sharedMaterial;
        private AttackIndicatorPresentationSettings settings;
        private readonly MaterialPropertyBlock propertyBlock = new();

        private Transform outer;
        private Renderer outerRenderer;
        private Transform inner;
        private Renderer innerRenderer;
        private Tween progressTween;
        private Tween flashTween;
        private Color baseColor;
        private AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center;
        private float progress;
        private bool isShowing;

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
            AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center)
        {
            this.EnsureHierarchy();
            if (this.outer == null)
            {
                return;
            }

            var wasShowing = this.isShowing;
            this.baseColor = color;
            this.origin = origin;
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
                this.ApplyProgressVisuals();
                this.StartProgressTween(Mathf.Max(0.01f, telegraphDuration));
            }
            else
            {
                this.ApplyProgressVisuals();
            }
        }

        /// <summary>
        /// Shows the outer hitbox only. No inner fill, so a path preview does not read as an imminent impact.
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
            this.outer.gameObject.SetActive(true);
            if (this.inner != null)
            {
                this.inner.gameObject.SetActive(false);
            }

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
        }

        public void MoveTo(Vector3 worldCenter)
        {
            if (!this.isShowing || this.outer == null)
            {
                return;
            }

            this.outer.position = worldCenter;
        }

        public void HoldAtFullSize()
        {
            if (!this.isShowing)
            {
                return;
            }

            this.StopProgressTween();
            this.progress = 1f;
            this.ApplyProgressVisuals();
        }

        public void PlayImpactAndHide()
        {
            if (!this.isShowing)
            {
                this.Hide();
                return;
            }

            this.StopProgressTween();
            this.progress = 1f;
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
                    target.ApplyColors(flashed);
                },
                Ease.OutQuad)
                .OnComplete(this, static target => target.Hide());
        }

        public void Hide()
        {
            this.StopAllTweens();
            this.progress = 0f;
            this.isShowing = false;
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
                DestroyOwned(this.outer.gameObject);
                this.outer = null;
                this.outerRenderer = null;
                this.inner = null;
                this.innerRenderer = null;
            }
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

        private void StartProgressTween(float duration)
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

            this.ApplyColors(this.baseColor);
        }

        private void ApplyColors(Color color)
        {
            this.ApplyColorTo(this.outerRenderer, WithAlpha(color, this.settings.OuterAlpha));
            this.ApplyColorTo(this.innerRenderer, WithAlpha(color, this.settings.InnerAlpha));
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
                DestroyOwned(col);
            }
        }

        private void StopAllTweens()
        {
            this.StopProgressTween();
            this.StopFlashTween();
        }

        private void StopProgressTween()
        {
            if (this.progressTween.isAlive)
            {
                this.progressTween.Stop();
            }
        }

        private void StopFlashTween()
        {
            if (this.flashTween.isAlive)
            {
                this.flashTween.Stop();
            }
        }

        private static void DestroyOwned(Object owned)
        {
            if (owned == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Object.Destroy(owned);
            }
            else
            {
                Object.DestroyImmediate(owned);
            }
        }
    }
}
