using System.Collections.Generic;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Dual-layer wind-up telegraphs: translucent outer (where) and growing opaque inner (when),
    /// driven by PrimeTween over the telegraph duration, with a brief white impact flash.
    /// </summary>
    public sealed class AttackTelegraphVisual : MonoBehaviour
    {
        private const string InnerChildName = "TelegraphInner";

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField]
        private Transform visual;

        [SerializeField]
        private Renderer visualRenderer;

        [SerializeField]
        private Color slashColor = new(1f, 0.72f, 0.12f, 0.55f);

        [SerializeField]
        private Color slamColor = new(1f, 0.18f, 0.12f, 0.6f);

        [SerializeField]
        private Color chargeColor = new(0.15f, 0.8f, 1f, 0.55f);

        [SerializeField]
        private Color beamColor = new(0.8f, 0.25f, 1f, 0.5f);

        [SerializeField]
        [Range(0.05f, 1f)]
        private float outerAlpha = 0.22f;

        [SerializeField]
        [Range(0.05f, 1f)]
        private float innerAlpha = 0.75f;

        [SerializeField]
        [Range(0.05f, 0.95f)]
        private float innerStartScale = 0.2f;

        [SerializeField]
        private Color impactFlashColor = Color.white;

        [SerializeField]
        private float impactFlashDuration = 0.08f;

        private readonly List<Transform> extras = new();
        private readonly List<Renderer> extraRenderers = new();
        private readonly List<Transform> extraInners = new();
        private readonly List<Renderer> extraInnerRenderers = new();

        private MaterialPropertyBlock propertyBlock;
        private Transform inner;
        private Renderer innerRenderer;
        private Tween progressTween;
        private Tween flashTween;
        private Vector3 shownSize;
        private Color baseColor;
        private float progress;
        private bool isShowing;

        /// <summary>
        /// Normalized grow progress for the current telegraph (0 at show, 1 at full).
        /// </summary>
        public float Progress => this.progress;

        public bool IsShowing => this.isShowing;

        private void Awake()
        {
            this.propertyBlock = new MaterialPropertyBlock();
            if (this.visual == null)
            {
                var existing = this.transform.Find("TelegraphVisual");
                this.visual = existing != null ? existing : this.transform;
            }

            if (this.visualRenderer == null && this.visual != null)
            {
                this.visualRenderer = this.visual.GetComponentInChildren<Renderer>();
            }

            this.EnsureInner(this.visual, ref this.inner, ref this.innerRenderer);
            this.Hide();
        }

        private void OnDisable()
        {
            this.StopAllTweens();
        }

        public void Show(Vector3 worldCenter, Vector3 size, CombatMoveId moveId, float telegraphDuration)
        {
            this.Show(worldCenter, size, this.GetColor(moveId), telegraphDuration);
        }

        public void Show(Vector3 worldCenter, Vector3 size, Color color, float telegraphDuration)
        {
            if (this.visual == null)
            {
                return;
            }

            this.EnsureInner(this.visual, ref this.inner, ref this.innerRenderer);

            var wasShowing = this.isShowing;
            this.baseColor = color;
            this.shownSize = ParentCompensated(this.visual, size);
            this.visual.gameObject.SetActive(true);
            this.visual.position = worldCenter;
            this.visual.localScale = this.shownSize;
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
        /// Repositions and resizes the active telegraph without resetting grow progress.
        /// </summary>
        public void UpdateLayout(Vector3 worldCenter, Vector3 size)
        {
            if (!this.isShowing || this.visual == null)
            {
                return;
            }

            this.shownSize = ParentCompensated(this.visual, size);
            this.visual.position = worldCenter;
            this.visual.localScale = this.shownSize;
            this.ApplyProgressVisuals();
        }

        public void MoveTo(Vector3 worldCenter)
        {
            if (this.visual == null || !this.isShowing)
            {
                return;
            }

            this.visual.position = worldCenter;
        }

        public void Hide()
        {
            this.StopAllTweens();
            this.progress = 0f;
            this.isShowing = false;

            if (this.visual != null && this.visual != this.transform)
            {
                this.visual.gameObject.SetActive(false);
            }

            this.HideExtras();
        }

        /// <summary>
        /// Snaps the inner layer to full size and holds the telegraph visible (e.g. LeapSlam flight).
        /// </summary>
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

        /// <summary>
        /// Brief white flash at impact, then hides the telegraph.
        /// </summary>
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

            if (this.impactFlashDuration <= 0f)
            {
                this.Hide();
                return;
            }

            this.StopFlashTween();
            this.flashTween = Tween.Custom(
                this,
                0f,
                1f,
                this.impactFlashDuration,
                static (target, t) =>
                {
                    var flashed = Color.Lerp(target.baseColor, target.impactFlashColor, t);
                    target.ApplyColors(flashed);
                },
                Ease.OutQuad)
                .OnComplete(this, static target => target.Hide());
        }

        public void ShowExtra(int index, Vector3 worldCenter, Vector3 size, Color color)
        {
            if (this.visual == null || this.visual == this.transform)
            {
                return;
            }

            while (this.extras.Count <= index)
            {
                this.CreateExtra();
            }

            var extra = this.extras[index];
            var extraInner = this.extraInners[index];
            extra.gameObject.SetActive(true);
            extra.position = worldCenter;
            extra.localScale = ParentCompensated(extra, size);
            this.ApplyColorTo(this.extraRenderers[index], this.WithAlpha(color, this.outerAlpha));
            if (extraInner != null)
            {
                extraInner.localScale = Vector3.one * this.InnerScaleFactor;
                this.ApplyColorTo(this.extraInnerRenderers[index], this.WithAlpha(color, this.innerAlpha));
            }
        }

        public void HideExtras()
        {
            for (var i = 0; i < this.extras.Count; i++)
            {
                if (this.extras[i] != null)
                {
                    this.extras[i].gameObject.SetActive(false);
                }
            }
        }

        public Color GetColor(CombatMoveId moveId) => moveId switch
        {
            CombatMoveId.MeleeSlash => this.slashColor,
            CombatMoveId.GroundSlam => this.slamColor,
            CombatMoveId.LeapSlam => this.slamColor,
            CombatMoveId.SlamBarrage => this.slamColor,
            CombatMoveId.ChargeAttack => this.chargeColor,
            CombatMoveId.Warp => this.chargeColor,
            CombatMoveId.BeamAttack => this.beamColor,
            _ => this.slashColor,
        };

        private float InnerScaleFactor => Mathf.Lerp(this.innerStartScale, 1f, this.progress);

        private void CreateExtra()
        {
            var clone = Instantiate(this.visual.gameObject, this.visual.parent);
            clone.name = "TelegraphExtra";
            var colliders = clone.GetComponentsInChildren<Collider>();
            for (var i = 0; i < colliders.Length; i++)
            {
                Destroy(colliders[i]);
            }

            clone.SetActive(false);
            this.extras.Add(clone.transform);
            this.extraRenderers.Add(clone.GetComponent<Renderer>());

            Transform extraInner = null;
            Renderer extraInnerRenderer = null;
            this.EnsureInner(clone.transform, ref extraInner, ref extraInnerRenderer);
            this.extraInners.Add(extraInner);
            this.extraInnerRenderers.Add(extraInnerRenderer);
        }

        private void EnsureInner(Transform outer, ref Transform innerTransform, ref Renderer innerRend)
        {
            if (outer == null)
            {
                return;
            }

            if (innerTransform == null)
            {
                var existing = outer.Find(InnerChildName);
                if (existing != null)
                {
                    innerTransform = existing;
                }
                else
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = InnerChildName;
                    var col = go.GetComponent<Collider>();
                    if (col != null)
                    {
                        Destroy(col);
                    }

                    go.transform.SetParent(outer, false);
                    go.transform.localPosition = Vector3.zero;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one * this.innerStartScale;

                    var outerRenderer = outer.GetComponent<Renderer>();
                    var newRenderer = go.GetComponent<Renderer>();
                    if (outerRenderer != null && newRenderer != null)
                    {
                        newRenderer.sharedMaterial = outerRenderer.sharedMaterial;
                    }

                    innerTransform = go.transform;
                }
            }

            if (innerRend == null && innerTransform != null)
            {
                innerRend = innerTransform.GetComponent<Renderer>();
            }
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
                this.inner.localScale = Vector3.one * this.InnerScaleFactor;
            }

            this.ApplyColors(this.baseColor);

            var factor = this.InnerScaleFactor;
            for (var i = 0; i < this.extraInners.Count; i++)
            {
                if (this.extras[i] != null && this.extras[i].gameObject.activeSelf && this.extraInners[i] != null)
                {
                    this.extraInners[i].localScale = Vector3.one * factor;
                }
            }
        }

        private void ApplyColors(Color color)
        {
            this.ApplyColorTo(this.visualRenderer, this.WithAlpha(color, this.outerAlpha));
            this.ApplyColorTo(this.innerRenderer, this.WithAlpha(color, this.innerAlpha));

            for (var i = 0; i < this.extras.Count; i++)
            {
                if (this.extras[i] == null || !this.extras[i].gameObject.activeSelf)
                {
                    continue;
                }

                this.ApplyColorTo(this.extraRenderers[i], this.WithAlpha(color, this.outerAlpha));
                if (i < this.extraInnerRenderers.Count)
                {
                    this.ApplyColorTo(this.extraInnerRenderers[i], this.WithAlpha(color, this.innerAlpha));
                }
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private void ApplyColorTo(Renderer target, Color color)
        {
            if (target == null)
            {
                return;
            }

            this.propertyBlock ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(this.propertyBlock);
            this.propertyBlock.SetColor(BaseColorId, color);
            target.SetPropertyBlock(this.propertyBlock);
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
    }
}
