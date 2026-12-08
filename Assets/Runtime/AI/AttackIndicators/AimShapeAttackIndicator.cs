using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using WalldoffStudios.AimIndicatorsV2;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.AttackIndicators
{
    /// <summary>
    /// Which Aim Indicators shape a telegraph uses. Matches the demo scene:
    /// cone, line, target, and parabolic arc.
    /// </summary>
    public enum AimTelegraphShape
    {
        Cone = 0,
        Line = 1,
        Target = 2,
        Parabolic = 3,
    }

    /// <summary>
    /// One danger zone drawn with an Aim Indicators shape. Slash, beam, slam, and
    /// warp stay on the side-view plane. Charge and the leap arc lie parallel to
    /// the ground and face world up. The package fill runs along the shape during
    /// the tell and turns cool white while the shared parry and timed-block window
    /// is open.
    /// </summary>
    public sealed class AimShapeAttackIndicator
    {
        private const float CameraNudge = 0.05f;
        private const float ConeInset = 1f;

        private static readonly Dictionary<AimTelegraphShape, Material> SharedMaterials = new();

        private readonly Transform parent;
        private AttackIndicatorPresentationSettings settings;
        private IndicatorBase indicator;
        private Tween progressTween;
        private Tween flashTween;
        private Vector3 worldCenter;
        private Vector3 zoneSize;
        private Color baseColor = Color.white;
        private AttackIndicatorOrigin origin = AttackIndicatorOrigin.Center;
        private readonly bool alignToGround;
        private float telegraphDuration = 0.01f;
        private float defenseWindowDuration;
        private float progress;
        private bool isShowing;
        private bool outerPreview;

        public AimShapeAttackIndicator(
            Transform parent,
            AttackIndicatorPresentationSettings settings,
            AimTelegraphShape shape,
            bool alignToGround = false)
        {
            this.parent = parent;
            this.settings = settings;
            this.Shape = shape;
            this.alignToGround = alignToGround;
            this.CreateIndicator();
            this.Hide();
        }

        public bool IsShowing => this.isShowing;

        public float Progress => this.progress;

        internal AimTelegraphShape Shape { get; }

        internal bool IsOuterPreview => this.outerPreview;

        internal Color MainColor { get; private set; }

        internal Color FillColor { get; private set; }

        internal float FillAmount { get; private set; }

        internal float Range => this.indicator != null ? this.indicator.Settings.Range : 0f;

        internal float Width => this.indicator != null ? this.indicator.Settings.MeshWidth : 0f;

        internal float FieldOfView => this.indicator != null ? this.indicator.Settings.FOV : 0f;

        internal float RadialSize => this.indicator != null ? this.indicator.Settings.RadialSize : 0f;

        internal Vector3 WorldPosition => this.indicator != null ? this.indicator.Transform.position : Vector3.zero;

        internal Vector3 AimDirection => this.indicator != null ? this.indicator.Transform.up : Vector3.up;

        internal Vector3 Forward => this.indicator != null ? this.indicator.Transform.forward : Vector3.forward;

        internal Vector3 EndPoint
        {
            get
            {
                if (this.indicator?.Settings.EndPointTarget != null)
                {
                    return this.indicator.Settings.EndPointTarget.position;
                }

                return this.WorldPosition + this.AimDirection * Mathf.Max(0f, this.Range - ConeInset);
            }
        }

        public void SetSettings(AttackIndicatorPresentationSettings value)
        {
            this.settings = value;
            if (this.isShowing)
            {
                this.Paint();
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
            if (this.indicator == null)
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
            this.Place();
            this.indicator.ToggleAim(true);

            if (!continueProgress)
            {
                this.StopAllTweens();
                this.progress = 0f;
                this.Paint();
                this.StartProgressTween(this.telegraphDuration);
            }
            else
            {
                this.Paint();
            }
        }

        /// <summary>
        /// The shape with no fill, so a charge lane reads as a path and not an imminent impact.
        /// </summary>
        public void ShowOuterPreview(Vector3 center, Vector3 size, Color color)
        {
            if (this.indicator == null)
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
            this.Place();
            this.indicator.ToggleAim(true);
            this.Paint();
        }

        public void UpdateLayout(Vector3 center, Vector3 size)
        {
            if (!this.isShowing || this.indicator == null)
            {
                return;
            }

            this.worldCenter = center;
            this.zoneSize = size;
            this.Place();
            this.Paint();
        }

        public void MoveTo(Vector3 center)
        {
            if (!this.isShowing || this.indicator == null)
            {
                return;
            }

            this.worldCenter = center;
            this.Place();
        }

        public void HoldAtFullSize()
        {
            if (!this.isShowing || this.outerPreview)
            {
                return;
            }

            this.StopProgressTween();
            this.progress = 1f;
            this.Paint();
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
                this.Paint();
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
                static (target, t) => target.PaintFlash(t),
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
            if (this.indicator != null)
            {
                this.indicator.ToggleAim(false);
            }
        }

        public void Dispose()
        {
            this.Hide();
            if (this.indicator == null)
            {
                return;
            }

            var go = this.indicator.gameObject;
            this.indicator = null;
            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(go);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        internal void SetProgress(float value)
        {
            this.StopProgressTween();
            this.progress = Mathf.Clamp01(value);
            if (this.isShowing && !this.outerPreview)
            {
                this.Paint();
            }
        }

        private void CreateIndicator()
        {
            if (this.parent == null)
            {
                return;
            }

            var options = this.BuildOptions(1f, 1f, 60f, 1f);
            this.indicator = IndicatorFactory.CreateIndicator(this.parent, ToPackage(this.Shape), options) as IndicatorBase;
            if (this.indicator == null)
            {
                return;
            }

            var renderer = this.indicator.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            this.indicator.ToggleAim(false);
        }

        private void Place()
        {
            if (this.Shape == AimTelegraphShape.Target)
            {
                var spot = this.worldCenter;
                spot.z -= CameraNudge;
                var diameter = Mathf.Max(this.zoneSize.x, this.zoneSize.y);
                this.ApplyOptions(spot, Quaternion.identity, 1f, diameter, 60f, diameter);
                return;
            }

            if (this.Shape == AimTelegraphShape.Parabolic)
            {
                this.PlaceArc();
                return;
            }

            Travel(this.origin, this.zoneSize, out var travel, out var span, out var cross);
            span = Mathf.Max(0.2f, span);
            cross = Mathf.Max(0.2f, cross);
            Vector3 position;
            float range;
            float fov = 60f;
            if (this.Shape == AimTelegraphShape.Cone)
            {
                position = this.worldCenter - travel * (span * 0.5f + ConeInset);
                range = span + ConeInset;
                fov = Mathf.Clamp(
                    2f * Mathf.Atan2(cross * 0.5f, span) * Mathf.Rad2Deg,
                    12f,
                    120f);
            }
            else
            {
                position = this.worldCenter - travel * (span * 0.5f);
                range = Mathf.Max(span, cross);
            }

            position.z = this.worldCenter.z - CameraNudge;
            var rotation = this.Shape == AimTelegraphShape.Line && this.alignToGround
                ? LieOnGround(travel)
                : FaceCamera(travel);
            this.ApplyOptions(position, rotation, range, cross, fov, cross);
        }

        private void PlaceArc()
        {
            var anchor = this.parent != null && this.parent.parent != null ? this.parent.parent : this.parent;
            var origin = anchor != null ? anchor.position : this.worldCenter;
            origin.z = this.worldCenter.z - CameraNudge;
            var flat = this.worldCenter - origin;
            flat.y = 0f;
            flat.z = 0f;
            var travel = flat.sqrMagnitude > 0.04f ? flat.normalized : Vector3.right;
            var distance = Mathf.Max(0.5f, flat.magnitude);
            var width = Mathf.Clamp(Mathf.Max(this.zoneSize.x, this.zoneSize.y) * 0.35f, 0.4f, 1.5f);
            this.ApplyOptions(origin, LieOnGround(travel), distance, width, 60f, width);
            if (this.indicator.Settings.EndPointTarget != null)
            {
                var landing = this.worldCenter;
                landing.z = origin.z;
                this.indicator.Settings.EndPointTarget.position = landing;
            }

            if (this.indicator is ParabolicIndicator arc)
            {
                arc.RefreshPath();
            }
        }

        private void ApplyOptions(Vector3 position, Quaternion rotation, float range, float width, float fov, float radial)
        {
            var options = this.BuildOptions(range, width, fov, radial);
            this.indicator.ApplyOptions(options);
            this.indicator.Transform.SetPositionAndRotation(position, rotation);
        }

        private IndicatorOptions BuildOptions(float range, float width, float fov, float radial)
        {
            var art = Resources.Load<AimTelegraphArt>("AimTelegraphArt");
            var texture = art != null ? art.For(this.Shape) : null;
            return new IndicatorOptions
            {
                Name = "Aim " + this.Shape,
                Is2D = true,
                UseDecal = false,
                UseHitDetection = false,
                FollowSurface = false,
                DrawDebug = false,
                AlwaysDisplayIndicator = false,
                UseFillEffect = false,
                Brightness = 1.2f,
                Distortion = 0.032f,
                EdgePadding = 0f,
                Offset = 0f,
                Raycasts = 32,
                Range = Mathf.Max(0.2f, range),
                MeshWidth = Mathf.Max(0.15f, width),
                FOV = fov,
                RadialSize = Mathf.Max(0.2f, radial),
                ParabolicPoints = 32,
                AdaptiveHeight = true,
                HeightPerDistance = 0.45f,
                MinHeight = 1.5f,
                MaxHeight = 4f,
                ExtendToGround = false,
                Material = SharedMaterial(this.Shape),
                MainTexture = texture,
            };
        }

        private void Paint()
        {
            if (this.indicator == null)
            {
                return;
            }

            var main = new Color(this.baseColor.r, this.baseColor.g, this.baseColor.b, 1f);
            var open = !this.outerPreview && this.defenseWindowDuration > 0f &&
                       this.progress >= DefenseWindowMark.WindowStart(this.telegraphDuration, this.defenseWindowDuration);
            var fill = open ? DefenseWindowMark.WindowColor : main;
            this.MainColor = main;
            this.FillColor = fill;
            this.FillAmount = this.outerPreview ? 0f : this.progress;
            this.indicator.SetColors(main, fill);
            this.indicator.SetFillAmount(this.FillAmount);
        }

        private void PaintFlash(float t)
        {
            if (this.indicator == null)
            {
                return;
            }

            var flash = this.settings.ImpactFlashColor;
            this.indicator.SetColors(
                Color.Lerp(this.MainColor, flash, t),
                Color.Lerp(this.FillColor, flash, t));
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
                    target.Paint();
                });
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

        private void StopAllTweens()
        {
            this.StopProgressTween();
            this.StopFlashTween();
        }

        private static Quaternion FaceCamera(Vector3 travel)
        {
            var direction = travel.sqrMagnitude > 0.0001f ? travel.normalized : Vector3.right;
            return Quaternion.LookRotation(Vector3.forward, direction);
        }

        /// <summary>
        /// 2D meshes run along local up and face along local forward.
        /// Lay that face on the ground, pointing at world up, and run the shape
        /// along the horizontal aim.
        /// </summary>
        private static Quaternion LieOnGround(Vector3 travel)
        {
            var direction = travel;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector3.right;
            }

            return Quaternion.LookRotation(Vector3.up, direction.normalized);
        }

        private static void Travel(AttackIndicatorOrigin origin, Vector3 size, out Vector3 travel, out float span, out float cross)
        {
            switch (origin)
            {
                case AttackIndicatorOrigin.Right:
                case AttackIndicatorOrigin.Back:
                    travel = Vector3.left;
                    span = size.x;
                    cross = size.y;
                    break;
                case AttackIndicatorOrigin.Top:
                    travel = Vector3.down;
                    span = size.y;
                    cross = size.x;
                    break;
                case AttackIndicatorOrigin.Bottom:
                case AttackIndicatorOrigin.Forward:
                    travel = Vector3.up;
                    span = size.y;
                    cross = size.x;
                    break;
                default:
                    travel = Vector3.right;
                    span = size.x;
                    cross = size.y;
                    break;
            }
        }

        private static IndicatorType ToPackage(AimTelegraphShape shape)
        {
            switch (shape)
            {
                case AimTelegraphShape.Line:
                    return IndicatorType.LINE;
                case AimTelegraphShape.Target:
                    return IndicatorType.TARGET;
                case AimTelegraphShape.Parabolic:
                    return IndicatorType.PARABOLIC;
                default:
                    return IndicatorType.CONE;
            }
        }

        private static Material SharedMaterial(AimTelegraphShape shape)
        {
            if (SharedMaterials.TryGetValue(shape, out var existing) && existing != null)
            {
                return existing;
            }

            var art = Resources.Load<AimTelegraphArt>("AimTelegraphArt");
            var source = art != null ? art.MaterialFor(shape) : null;
            Material material;
            if (source != null)
            {
                material = new Material(source);
            }
            else
            {
                var shader = Shader.Find(ShaderName(shape));
                if (shader == null)
                {
                    return null;
                }

                material = new Material(shader);
            }

            material.name = "AimTelegraph " + shape;
            material.hideFlags = HideFlags.HideAndDontSave;
            SharedMaterials[shape] = material;
            return material;
        }

        private static string ShaderName(AimTelegraphShape shape)
        {
            switch (shape)
            {
                case AimTelegraphShape.Line:
                    return "TravisRFrench/ActionPlatformer/AimLine";
                case AimTelegraphShape.Target:
                    return "TravisRFrench/ActionPlatformer/AimTarget";
                case AimTelegraphShape.Parabolic:
                    return "TravisRFrench/ActionPlatformer/AimParabolic";
                default:
                    return "TravisRFrench/ActionPlatformer/AimCone";
            }
        }
    }
}
