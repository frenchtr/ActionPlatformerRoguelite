using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;
using WalldoffStudios.AimIndicatorsV2;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// One danger zone drawn with Aim Indicators 2D line quads.
    /// Outer silhouette, inner fill grown from <see cref="AttackIndicatorOrigin"/>, and a top defense-window band.
    /// </summary>
    public sealed class AimBoxAttackIndicator
    {
        private const float InnerCameraNudge = -0.02f;
        private const float BandCameraNudge = -0.04f;

        private readonly Transform parent;
        private AttackIndicatorPresentationSettings settings;
        private static Texture2D solidWhite;

        private Transform root;
        private LineIndicator outer;
        private LineIndicator inner;
        private LineIndicator windup;
        private LineIndicator window;
        private Tween progressTween;
        private Tween flashTween;
        private Vector3 worldCenter;
        private Vector3 zoneSize;
        private Color baseColor;
        private AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center;
        private float telegraphDuration = 0.01f;
        private float defenseWindowDuration;
        private float progress;
        private bool isShowing;
        private bool outerPreview;

        private Color outerColor;
        private Color innerColor;
        private Color windupColor;
        private Color windowColor;

        public AimBoxAttackIndicator(Transform parent, AttackIndicatorPresentationSettings settings)
        {
            this.parent = parent;
            this.settings = settings;
            this.Hide();
        }

        public bool IsShowing => this.isShowing;

        public float Progress => this.progress;

        internal bool IsOuterPreview => this.outerPreview;

        internal bool HasDefenseBand => this.IsDrawn(this.windup) || this.IsDrawn(this.window);

        internal bool HasWindupPiece => this.IsDrawn(this.windup);

        internal bool HasWindowPiece => this.IsDrawn(this.window);

        internal bool InnerIsVisible => this.IsDrawn(this.inner);

        internal Color OuterColor => this.outerColor;

        internal Color InnerColor => this.innerColor;

        internal Color WindupColor => this.windupColor;

        internal Color WindowPieceColor => this.windowColor;

        internal Vector3 WindupWorldCenter => QuadWorldCenter(this.windup);

        internal Vector3 WindupWorldSize => QuadWorldSize(this.windup);

        internal Vector3 WindowWorldCenter => QuadWorldCenter(this.window);

        internal Vector3 WindowWorldSize => QuadWorldSize(this.window);

        internal float StripeWorldHeight
        {
            get
            {
                if (this.HasWindowPiece)
                {
                    return this.WindowWorldSize.y;
                }

                if (this.HasWindupPiece)
                {
                    return this.WindupWorldSize.y;
                }

                return 0f;
            }
        }

        public void SetSettings(AttackIndicatorPresentationSettings value)
        {
            this.settings = value;
            if (this.isShowing)
            {
                this.ApplyLayout();
            }
        }

        public void Show(
            Vector3 center,
            Vector3 size,
            Color color,
            float duration,
            AttackIndicatorOrigin growthOrigin = AttackIndicatorOrigin.Center,
            float windowDuration = 0f)
        {
            this.EnsureLines();
            if (this.outer == null)
            {
                return;
            }

            var continueProgress = this.isShowing && !this.outerPreview;
            this.baseColor = color;
            this.origin = growthOrigin;
            this.worldCenter = center;
            this.zoneSize = size;
            this.telegraphDuration = Mathf.Max(0.01f, duration);
            this.defenseWindowDuration = Mathf.Max(0f, windowDuration);
            this.outerPreview = false;
            this.isShowing = true;

            if (!continueProgress)
            {
                this.StopAllTweens();
                this.progress = 0f;
                this.ApplyLayout();
                this.StartProgressTween(this.telegraphDuration);
            }
            else
            {
                this.ApplyLayout();
            }
        }

        /// <summary>
        /// Outer silhouette only. No inner fill and no defense band, so a lane preview is not an imminent impact.
        /// </summary>
        public void ShowOuterPreview(Vector3 center, Vector3 size, Color color)
        {
            this.EnsureLines();
            if (this.outer == null)
            {
                return;
            }

            this.StopAllTweens();
            this.baseColor = color;
            this.worldCenter = center;
            this.zoneSize = size;
            this.defenseWindowDuration = 0f;
            this.progress = 0f;
            this.outerPreview = true;
            this.isShowing = true;
            this.ApplyLayout();
        }

        public void UpdateLayout(Vector3 center, Vector3 size)
        {
            if (!this.isShowing)
            {
                return;
            }

            this.worldCenter = center;
            this.zoneSize = size;
            this.ApplyLayout();
        }

        public void MoveTo(Vector3 center)
        {
            if (!this.isShowing || this.root == null)
            {
                return;
            }

            this.worldCenter = center;
            this.AlignRoot(center);
        }

        public void HoldAtFullSize()
        {
            if (!this.isShowing || this.outerPreview)
            {
                return;
            }

            this.StopProgressTween();
            this.progress = 1f;
            this.ApplyLayout();
        }

        public void PlayImpactAndHide()
        {
            if (!this.isShowing)
            {
                this.Hide();
                return;
            }

            this.StopProgressTween();
            if (!this.outerPreview)
            {
                this.progress = 1f;
                this.ApplyLayout();
            }

            if (!UnityEngine.Application.isPlaying || this.settings.ImpactFlashDuration <= 0f)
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
                static (target, t) => target.ApplyColors(t),
                Ease.OutQuad)
                .OnComplete(this, static target => target.Hide());
        }

        public void Hide()
        {
            this.StopAllTweens();
            this.progress = 0f;
            this.isShowing = false;
            this.outerPreview = false;
            this.defenseWindowDuration = 0f;
            this.SetDrawn(this.outer, false);
            this.SetDrawn(this.inner, false);
            this.SetDrawn(this.windup, false);
            this.SetDrawn(this.window, false);
        }

        public void Dispose()
        {
            this.Hide();
            if (this.root == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(this.root.gameObject);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(this.root.gameObject);
            }

            this.root = null;
            this.outer = null;
            this.inner = null;
            this.windup = null;
            this.window = null;
        }

        internal void SetProgress(float value)
        {
            this.StopProgressTween();
            this.progress = Mathf.Clamp01(value);
            if (this.isShowing && !this.outerPreview)
            {
                this.ApplyLayout();
            }
        }

        private void ApplyLayout()
        {
            if (this.root == null || this.outer == null)
            {
                return;
            }

            this.AlignRoot(this.worldCenter);
            var width = Mathf.Max(0.01f, this.zoneSize.x);
            var height = Mathf.Max(0.01f, this.zoneSize.y);
            this.Place(this.outer, new Vector3(0f, -height * 0.5f, 0f), new Vector3(width, height, 1f));
            this.SetDrawn(this.outer, true);

            if (this.outerPreview)
            {
                this.SetDrawn(this.inner, false);
                this.SetDrawn(this.windup, false);
                this.SetDrawn(this.window, false);
                this.ApplyColors(0f);
                return;
            }

            AttackIndicatorGrowth.Evaluate(
                this.origin,
                this.progress,
                this.InnerStartScale,
                out var unitScale,
                out var unitPosition);
            var innerWidth = Mathf.Max(0.01f, width * unitScale.x);
            var innerHeight = Mathf.Max(0.01f, height * unitScale.y);
            var innerCenter = new Vector3(width * unitPosition.x, height * unitPosition.y, InnerCameraNudge);
            this.Place(
                this.inner,
                innerCenter + new Vector3(0f, -innerHeight * 0.5f, 0f),
                new Vector3(innerWidth, innerHeight, 1f));
            this.SetDrawn(this.inner, true);

            var mark = DefenseWindowMark.Evaluate(
                this.worldCenter,
                this.zoneSize,
                this.telegraphDuration,
                this.defenseWindowDuration,
                this.progress,
                this.StripeThickness);
            this.PlaceBand(this.windup, mark.HasWindup, mark.WindupCenter, mark.WindupSize);
            this.PlaceBand(this.window, mark.HasWindow, mark.WindowCenter, mark.WindowSize);
            this.ApplyColors(0f);
        }

        private void PlaceBand(LineIndicator line, bool visible, Vector3 markCenter, Vector3 markSize)
        {
            if (!visible)
            {
                this.SetDrawn(line, false);
                return;
            }

            var localCenter = markCenter - this.root.position;
            this.Place(
                line,
                new Vector3(localCenter.x, localCenter.y - markSize.y * 0.5f, BandCameraNudge),
                new Vector3(Mathf.Max(0.0001f, markSize.x), Mathf.Max(0.0001f, markSize.y), 1f));
            this.SetDrawn(line, true);
        }

        private void Place(LineIndicator line, Vector3 localPosition, Vector3 localScale)
        {
            var transform = line.Transform;
            transform.localRotation = Quaternion.identity;
            transform.localScale = localScale;
            transform.localPosition = localPosition;
        }

        private void ApplyColors(float flash)
        {
            var outerRgb = Color.Lerp(this.baseColor, this.settings.ImpactFlashColor, flash);
            var innerSource = this.InnerUsesWindowColor ? this.WindowTint : this.baseColor;
            var innerRgb = Color.Lerp(innerSource, this.settings.ImpactFlashColor, flash);
            var windupRgb = Color.Lerp(this.baseColor, this.settings.ImpactFlashColor, flash);
            var windowRgb = Color.Lerp(this.WindowTint, this.settings.ImpactFlashColor, flash);

            this.outerColor = WithAlpha(outerRgb, this.settings.OuterAlpha);
            this.innerColor = WithAlpha(innerRgb, this.settings.InnerAlpha);
            this.windupColor = WithAlpha(windupRgb, this.settings.InnerAlpha);
            this.windowColor = WithAlpha(windowRgb, this.WindowTint.a);

            Paint(this.outer, this.outerColor);
            Paint(this.inner, this.innerColor);
            Paint(this.windup, this.windupColor);
            Paint(this.window, this.windowColor);
        }

        private bool InnerUsesWindowColor =>
            DefenseWindowMark.Evaluate(
                this.worldCenter,
                this.zoneSize,
                this.telegraphDuration,
                this.defenseWindowDuration,
                this.progress,
                this.StripeThickness).InnerUsesWindowColor;

        private void AlignRoot(Vector3 center)
        {
            this.root.localScale = Vector3.one;
            this.root.SetPositionAndRotation(center, Quaternion.identity);
            var lossy = this.root.lossyScale;
            this.root.localScale = new Vector3(
                1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
                1f / Mathf.Max(0.0001f, Mathf.Abs(lossy.z)));
            this.root.SetPositionAndRotation(center, Quaternion.identity);
        }

        private void EnsureLines()
        {
            if (this.outer != null || this.parent == null)
            {
                return;
            }

            var rootObject = new GameObject("AimAttackIndicator");
            rootObject.transform.SetParent(this.parent, false);
            this.root = rootObject.transform;
            this.outer = this.CreateLine("AttackIndicatorOuter");
            this.inner = this.CreateLine("AttackIndicatorInner");
            this.windup = this.CreateLine("AttackIndicatorWindup");
            this.window = this.CreateLine("AttackIndicatorWindow");
            this.Hide();
        }

        private LineIndicator CreateLine(string lineName)
        {
            var line = IndicatorFactory.CreateLine(
                this.root,
                new IndicatorOptions
                {
                    Name = lineName,
                    Is2D = true,
                    UseDecal = false,
                    UseHitDetection = false,
                    DrawDebug = false,
                    UseFillEffect = false,
                    Range = 1f,
                    MeshWidth = 1f,
                    EdgePadding = 0f,
                    Brightness = 1f,
                    MainColor = Color.white,
                    FillColor = Color.white,
                    AlwaysDisplayIndicator = false,
                });
            line.SetFillAmount(0f);
            line.SetTexture(SolidWhite());
            var renderer = line.GameObject.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            line.ToggleAim(false);
            return line;
        }

        private void StartProgressTween(float duration)
        {
            if (!UnityEngine.Application.isPlaying)
            {
                return;
            }

            this.progressTween = Tween.Custom(
                this,
                0f,
                1f,
                duration,
                static (target, value) =>
                {
                    target.progress = value;
                    target.ApplyLayout();
                },
                Ease.InCubic);
        }

        private float StripeThickness =>
            this.settings.DefenseWindowStripeThickness > 0f
                ? this.settings.DefenseWindowStripeThickness
                : DefenseWindowMark.DefaultStripeThickness;

        private float InnerStartScale =>
            this.settings.InnerStartScale > 0f
                ? Mathf.Clamp(this.settings.InnerStartScale, 0.05f, 0.95f)
                : 0.2f;

        private Color WindowTint =>
            this.settings.DefenseWindowColor.a > 0f
                ? this.settings.DefenseWindowColor
                : DefenseWindowMark.WindowColor;

        private static void Paint(LineIndicator line, Color color)
        {
            if (line == null)
            {
                return;
            }

            line.Settings.MainColor = color;
            line.Settings.FillColor = color;
            line.SetColors(color, color);
            line.SetFillAmount(0f);
        }

        private void SetDrawn(LineIndicator line, bool drawn)
        {
            line?.ToggleAim(drawn);
        }

        private bool IsDrawn(LineIndicator line)
        {
            if (line == null)
            {
                return false;
            }

            var renderer = line.GameObject.GetComponent<Renderer>();
            return renderer != null && renderer.enabled && line.GameObject.activeInHierarchy;
        }

        private static Vector3 QuadWorldCenter(LineIndicator line)
        {
            if (line == null)
            {
                return Vector3.zero;
            }

            var transform = line.Transform;
            return transform.position + Vector3.up * (Mathf.Abs(transform.lossyScale.y) * 0.5f);
        }

        private static Vector3 QuadWorldSize(LineIndicator line)
        {
            if (line == null)
            {
                return Vector3.zero;
            }

            var scale = line.Transform.lossyScale;
            return new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 0f);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static Texture2D SolidWhite()
        {
            if (solidWhite != null)
            {
                return solidWhite;
            }

            solidWhite = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "AttackIndicatorSolid",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,
            };
            solidWhite.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            solidWhite.Apply(false, true);
            return solidWhite;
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
