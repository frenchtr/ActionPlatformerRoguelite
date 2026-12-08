using System;
using System.Collections;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2
{
    public class ConeIndicator : IndicatorBase, IFieldOfViewIndicator
    {
        // IndicatorSettings clamps Raycasts to 360 and the mesh shader declares
        // _Lengths[361]. Reserve that full capacity when shape resources are built:
        // Unity locks an MPB array property to the length of its first value.
        private const int ShaderLengthCapacity = 361;
        private const float MinimumTransformScale = 0.000001f;

        private sealed class ApplyOptionsState
        {
            public bool IsDrawing;
            public bool DrawingRoutineRunning;
            public bool FovRoutineRunning;
            public float CurrentFov;
            public int ConfiguredRaycasts;
            public bool ConfiguredAsDecal;
            public bool ReserveShaderLengthCapacity;
            public float[] Lengths;
            public float[] TargetLengths;
            public float[] ShaderLengths;
            public bool RaycastBuffersCreated;
            public Texture2D LengthTexture;
            public Color32[] LengthPixels;
        }

        private bool isDrawing;
        private bool configuredAsDecal;
        private Coroutine drawingRoutine;
        private Coroutine fovRoutine;
        private float currentFov;
        private int configuredRaycasts = -1;
        private bool reserveShaderLengthCapacity;

        private readonly RaycastHit2D[] rayhit2D = new RaycastHit2D[1];
        private float[] lengths = Array.Empty<float>();
        private float[] targetLengths = Array.Empty<float>();
        private readonly float[] shaderLengths = new float[ShaderLengthCapacity];

        private NativeArray<RaycastCommand> raycastCommands;
        private NativeArray<RaycastHit> raycastResults;

        // A tiny RGBA32 lookup texture avoids a 361-element fragment-uniform
        // array, which exceeds constant limits on several mobile GPUs.
        private Texture2D lengthTexture;
        private Color32[] lengthPixels = Array.Empty<Color32>();

        private static readonly int VectorLengths = Shader.PropertyToID("_Lengths");
        private static readonly int LengthsTex = Shader.PropertyToID("_LengthsTex");
        private static readonly int LengthTextureWidth = Shader.PropertyToID("_LengthTextureWidth");
        private static readonly int ConeInsetNormalized = Shader.PropertyToID("_ConeInsetNormalized");
        private static readonly int ConeCentered = Shader.PropertyToID("_ConeCentered");
        private static readonly int IndicatorShape = Shader.PropertyToID("_IndicatorType");
        private static readonly int Range = Shader.PropertyToID("_Range");
        private static readonly int Fov = Shader.PropertyToID("_FOV");
        private static readonly int Points = Shader.PropertyToID("_Points");
        private static readonly int Is2DProperty = Shader.PropertyToID("_Is2D");
        private static readonly int DistortionAmount = Shader.PropertyToID("_DistortionAmount");

        public float FieldOfView => Settings.FOV;

        public override Vector3 EndPointWorld
        {
            get
            {
                int centerIndex = lengths.Length / 2;
                float distance = lengths[centerIndex] * settings.Range;
                Vector3 localEnd = Is2D
                    ? Vector3.up * distance
                    : Vector3.forward * distance;
                return transform.TransformPoint(localEnd);
            }
        }

        /// <summary>Returns one unsmoothed cone-ray distance in indicator-local units.</summary>
        public float GetTargetHitDistance(int raycastIndex)
        {
            if (raycastIndex < 0 || raycastIndex >= targetLengths.Length)
            {
                throw new System.ArgumentOutOfRangeException(nameof(raycastIndex));
            }

            return targetLengths[raycastIndex] * settings.Range;
        }

        protected override void SetIndicatorType() => IndicatorType = IndicatorType.CONE;

        protected override void OnInitialize()
        {
            currentFov = settings.FOV;

            CreateShapeResources();
            SetRenderFloat(IndicatorShape, 0.0f);
            SetDistortion(settings.Distortion);
            SetRange(settings.Range);
            if (Application.isPlaying && settings.UseHitDetection) ResizeRaycastBuffers();
            SetFovProperties();
            ToggleAimRenderer(false);
            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            StartDrawingRoutineIfNeeded();
        }

        private void OnEnable()
        {
            if (Application.isPlaying && IsInitialized && settings.UseHitDetection)
                ResizeRaycastBuffers();

            if (IsInitialized) StartDrawingRoutineIfNeeded();
        }

        private void OnDisable()
        {
            if (drawingRoutine != null) StopCoroutine(drawingRoutine);
            drawingRoutine = null;
        }

        protected override void OnDestroy()
        {
            DisposeRaycastBuffers();
            DestroyLengthTexture();
            base.OnDestroy();
        }

        protected override object CaptureDerivedApplyOptionsState()
        {
            return new ApplyOptionsState
            {
                IsDrawing = isDrawing,
                DrawingRoutineRunning = drawingRoutine != null,
                FovRoutineRunning = fovRoutine != null,
                CurrentFov = currentFov,
                ConfiguredRaycasts = configuredRaycasts,
                ConfiguredAsDecal = configuredAsDecal,
                ReserveShaderLengthCapacity = reserveShaderLengthCapacity,
                Lengths = (float[])lengths.Clone(),
                TargetLengths = (float[])targetLengths.Clone(),
                ShaderLengths = (float[])shaderLengths.Clone(),
                RaycastBuffersCreated = raycastCommands.IsCreated ||
                                        raycastResults.IsCreated,
                LengthTexture = lengthTexture,
                LengthPixels = (Color32[])lengthPixels.Clone(),
            };
        }

        protected override void RestoreDerivedApplyOptionsState(object state)
        {
            if (!(state is ApplyOptionsState snapshot)) return;

            if (drawingRoutine != null) StopCoroutine(drawingRoutine);
            drawingRoutine = null;
            if (fovRoutine != null) StopCoroutine(fovRoutine);
            fovRoutine = null;

            if (lengthTexture != null && lengthTexture != snapshot.LengthTexture)
                ReleaseOwnedRuntimeObject(lengthTexture);

            isDrawing = snapshot.IsDrawing;
            currentFov = snapshot.CurrentFov;
            configuredRaycasts = snapshot.ConfiguredRaycasts;
            configuredAsDecal = snapshot.ConfiguredAsDecal;
            reserveShaderLengthCapacity = snapshot.ReserveShaderLengthCapacity;
            lengths = snapshot.Lengths;
            targetLengths = snapshot.TargetLengths;
            Array.Copy(
                snapshot.ShaderLengths,
                shaderLengths,
                Mathf.Min(snapshot.ShaderLengths.Length, shaderLengths.Length));
            lengthTexture = snapshot.LengthTexture;
            lengthPixels = snapshot.LengthPixels;
            if (lengthTexture != null &&
                lengthPixels.Length == lengthTexture.width * lengthTexture.height)
            {
                lengthTexture.SetPixels32(lengthPixels);
                lengthTexture.Apply(false, false);
            }

            DisposeRaycastBuffers();
            if (snapshot.RaycastBuffersCreated && Is2D == false &&
                UsesSurfaceFollowing == false)
            {
                ResizeRaycastBuffers();
            }

            if (snapshot.DrawingRoutineRunning)
                StartDrawingRoutineIfNeeded();
            if (snapshot.FovRoutineRunning && Application.isPlaying &&
                isActiveAndEnabled &&
                Mathf.Abs(currentFov - settings.FOV) > 0.05f)
            {
                fovRoutine = StartCoroutine(LerpFovRoutine());
            }
        }

        public override void OnValuesUpdated()
        {
            base.OnValuesUpdated();

            if (configuredRaycasts != settings.Raycasts || configuredAsDecal != UsesDecal)
            {
                CreateShapeResources();
                if (settings.UseHitDetection &&
                    (Application.isPlaying || raycastCommands.IsCreated))
                {
                    ResizeRaycastBuffers();
                }
            }

            if (settings.UseHitDetection == false)
            {
                isDrawing = false;
                if (drawingRoutine != null) StopCoroutine(drawingRoutine);
                drawingRoutine = null;
                DisposeRaycastBuffers();
                ResetHitLengths();
            }

            SetRenderFloat(IndicatorShape, 0.0f);
            SetDistortion(settings.Distortion);
            SetRange(settings.Range);
            SetFovProperties();
            SetFOV(settings.FOV);

            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            StartDrawingRoutineIfNeeded();
        }

        /// <summary>
        /// Lerps the cone towards a new field of view at runtime. Neither backend
        /// rebuilds topology; the mesh shader or projector footprint is updated.
        /// </summary>
        public void SetFOV(float targetFov)
        {
            Settings.FOV = targetFov;
            if (Application.isPlaying == false || isActiveAndEnabled == false)
            {
                currentFov = settings.FOV;
                SetFovProperties();
                return;
            }

            if (fovRoutine != null) StopCoroutine(fovRoutine);
            fovRoutine = StartCoroutine(LerpFovRoutine());
        }

        private IEnumerator LerpFovRoutine()
        {
            while (Mathf.Abs(currentFov - settings.FOV) > 0.05f)
            {
                float t = 1.0f - Mathf.Exp(-settings.FovLerpSpeed * Time.deltaTime);
                currentFov = Mathf.Lerp(currentFov, settings.FOV, t);
                SetFovProperties();
                yield return null;
            }

            currentFov = settings.FOV;
            SetFovProperties();
            fovRoutine = null;
        }

        private void CreateShapeResources()
        {
            configuredAsDecal = UsesDecal;
            if (UsesDecal)
            {
                meshFilter.sharedMesh = null;
                TrackGeneratedMesh();
            }
            else
            {
                MeshGenerator.CreateConeMesh(settings.Raycasts, settings.Range, meshFilter);
                TrackGeneratedMesh();
                UpdateMeshBounds();
                DestroyLengthTexture();
            }

            configuredRaycasts = settings.Raycasts;
            lengths = new float[configuredRaycasts + 1];
            targetLengths = new float[configuredRaycasts + 1];
            for (int i = 0; i < lengths.Length; i++)
            {
                lengths[i] = 1.0f;
                targetLengths[i] = 1.0f;
            }
            for (int i = 0; i < shaderLengths.Length; i++)
                shaderLengths[i] = 1.0f;

            if (UsesDecal) EnsureLengthTexture();
            reserveShaderLengthCapacity = UsesDecal == false;
            SetVertLengths();
        }

        private void EnsureLengthTexture()
        {
            int width = Mathf.Max(1, configuredRaycasts + 1);
            if (lengthTexture != null && lengthTexture.width == width) return;

            DestroyLengthTexture();
            lengthTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false, true)
            {
                name = $"{name} Cone Hit Lengths",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
                hideFlags = HideFlags.HideAndDontSave,
            };
            lengthPixels = new Color32[width];
            SetRenderTexture(LengthsTex, lengthTexture);
            SetRenderFloat(LengthTextureWidth, width);
        }

        private void DestroyLengthTexture()
        {
            if (lengthTexture == null) return;

            ReleaseOwnedRuntimeObject(lengthTexture);
            lengthTexture = null;
            lengthPixels = Array.Empty<Color32>();
        }

        private void ResizeRaycastBuffers(
            Allocator allocator = Allocator.Persistent)
        {
            if (Is2D || UsesSurfaceFollowing)
            {
                DisposeRaycastBuffers();
                return;
            }

            int count = settings.Raycasts + 1;
            if (raycastCommands.IsCreated && raycastCommands.Length == count) return;

            DisposeRaycastBuffers();
            raycastCommands = new NativeArray<RaycastCommand>(count, allocator);
            raycastResults = new NativeArray<RaycastHit>(count, allocator);
        }

        private void DisposeRaycastBuffers()
        {
            if (raycastCommands.IsCreated) raycastCommands.Dispose();
            if (raycastResults.IsCreated) raycastResults.Dispose();
        }

        public override void ToggleAim(bool toggle)
        {
            ToggleAimRenderer(toggle);

            isDrawing = ShouldDisplayIndicator(AimVisibilityRequested) &&
                        settings.UseHitDetection;
            StartDrawingRoutineIfNeeded();
        }

        /// <summary>
        /// Immediately refreshes collision distances. Retraction is applied in the
        /// same call so the visible cone can never ease through a newly hit obstacle.
        /// </summary>
        public void RefreshHitDetection()
        {
            if (settings.UseHitDetection == false)
            {
                ResetHitLengths();
                return;
            }

            bool usesTemporaryBuffers = Application.isPlaying == false &&
                                        Is2D == false &&
                                        UsesSurfaceFollowing == false;
            if (Is2D == false && UsesSurfaceFollowing == false)
            {
                ResizeRaycastBuffers(
                    usesTemporaryBuffers ? Allocator.TempJob : Allocator.Persistent);
            }

            try
            {
                UpdateHitPoints();
            }
            finally
            {
                if (usesTemporaryBuffers) DisposeRaycastBuffers();
            }
        }

        private void StartDrawingRoutineIfNeeded()
        {
            if (Application.isPlaying == false || isActiveAndEnabled == false ||
                isDrawing == false)
            {
                if (drawingRoutine != null) StopCoroutine(drawingRoutine);
                drawingRoutine = null;
                return;
            }

            ResizeRaycastBuffers();
            if (drawingRoutine == null)
                drawingRoutine = StartCoroutine(UpdateMeshRoutine());
        }

        private IEnumerator UpdateMeshRoutine()
        {
            float timer = settings.TimeBetweenRaycasts;
            while (isDrawing)
            {
                timer += Time.deltaTime;
                if (timer >= settings.TimeBetweenRaycasts)
                {
                    UpdateHitPoints();
                    timer = 0.0f;
                }

                SmoothLengths();
                yield return null;
            }

            drawingRoutine = null;
        }

        private void UpdateHitPoints()
        {
            if (Is2D)
            {
                UpdateHitPoints2D();
            }
            else
            {
                UpdateHitPoints3D();
            }

            ClampDisplayedLengthsToObstacles();
        }

        private void ClampDisplayedLengthsToObstacles()
        {
            bool changed = false;
            for (int i = 0; i < lengths.Length; i++)
            {
                if (targetLengths[i] >= lengths[i]) continue;
                lengths[i] = targetLengths[i];
                changed = true;
            }

            if (changed) SetVertLengths();
        }

        // Retraction is conservative and immediate; only expansion eases. This
        // prevents a smoothed decal from visibly trailing across obstacle tops.
        private void SmoothLengths()
        {
            float t = 1.0f - Mathf.Exp(-settings.HitLerpSpeed * Time.deltaTime);
            for (int i = 0; i < lengths.Length; i++)
            {
                lengths[i] = targetLengths[i] < lengths[i]
                    ? targetLengths[i]
                    : Mathf.Lerp(lengths[i], targetLengths[i], t);
            }

            SetVertLengths();
        }

        // 3D hit detection runs as one multithreaded RaycastCommand batch.
        private void UpdateHitPoints3D()
        {
            Vector3 origin = transform.position;

            if (UsesSurfaceFollowing)
            {
                for (int i = 0; i <= settings.Raycasts; i++)
                {
                    Vector3 direction = GetWorldRayDirection(
                        i,
                        out float worldUnitsPerLocalUnit);
                    float maxWorldDistance =
                        settings.Range * worldUnitsPerLocalUnit;
                    float localDistance = TryCastAlongSurface(
                        origin,
                        direction,
                        maxWorldDistance,
                        out float surfaceHitDistance,
                        out _,
                        out _)
                        ? surfaceHitDistance / worldUnitsPerLocalUnit
                        : settings.Range;
                    targetLengths[i] = Mathf.Clamp01(
                        (localDistance + settings.Offset) / settings.Range);
                }

                return;
            }

            QueryParameters query = new QueryParameters(settings.ObstacleMask);

            for (int i = 0; i <= settings.Raycasts; i++)
            {
                Vector3 direction = GetWorldRayDirection(
                    i,
                    out float worldUnitsPerLocalUnit);
                float maxWorldDistance = settings.Range * worldUnitsPerLocalUnit;
                raycastCommands[i] = new RaycastCommand(
                    origin,
                    direction,
                    query,
                    maxWorldDistance);

                if (settings.DrawDebug)
                    Debug.DrawRay(
                        origin,
                        direction * maxWorldDistance,
                        Color.red,
                        settings.TimeBetweenRaycasts);
            }

            JobHandle handle = RaycastCommand.ScheduleBatch(raycastCommands, raycastResults, 16);
            handle.Complete();

            for (int i = 0; i <= settings.Raycasts; i++)
            {
                GetWorldRayDirection(i, out float worldUnitsPerLocalUnit);
                float localDistance = raycastResults[i].collider != null
                    ? raycastResults[i].distance / worldUnitsPerLocalUnit
                    : settings.Range;
                targetLengths[i] = Mathf.Clamp01(
                    (localDistance + settings.Offset) / settings.Range);
            }
        }

        private void UpdateHitPoints2D()
        {
            for (int i = 0; i <= settings.Raycasts; i++)
            {
                Vector3 worldDirection = GetWorldRayDirection(
                    i,
                    out float worldUnitsPerLocalUnit);
                Vector2 direction = new Vector2(
                    worldDirection.x,
                    worldDirection.y).normalized;
                float maxWorldDistance = settings.Range * worldUnitsPerLocalUnit;

                if (settings.DrawDebug)
                {
                    Debug.DrawRay(
                        transform.position,
                        direction * maxWorldDistance,
                        Color.red,
                        settings.TimeBetweenRaycasts);
                }

                int hitCount = Physics2D.RaycastNonAlloc(
                    transform.position,
                    direction,
                    rayhit2D,
                    maxWorldDistance,
                    settings.ObstacleMask);
                float localDistance = hitCount > 0 && rayhit2D[0].collider != null
                    ? rayhit2D[0].distance / worldUnitsPerLocalUnit
                    : settings.Range;
                targetLengths[i] = Mathf.Clamp01(
                    (localDistance + settings.Offset) / settings.Range);
            }
        }

        // The shader fan is local-space geometry. Transform each unit ray vector so
        // non-uniform scale affects its world direction/range exactly once, then use
        // the same factor to convert Physics hit distances back to local units.
        private Vector3 GetWorldRayDirection(
            int raycastIndex,
            out float worldUnitsPerLocalUnit)
        {
            float angle = -currentFov * 0.5f +
                          currentFov * raycastIndex / settings.Raycasts;
            float radians = angle * Mathf.Deg2Rad;
            Vector3 localDirection = Is2D
                ? new Vector3(Mathf.Sin(radians), Mathf.Cos(radians), 0.0f)
                : new Vector3(Mathf.Sin(radians), 0.0f, Mathf.Cos(radians));
            Vector3 worldStep = transform.TransformVector(localDirection);
            worldUnitsPerLocalUnit = Mathf.Max(
                worldStep.magnitude,
                MinimumTransformScale);
            return worldStep.sqrMagnitude >
                   MinimumTransformScale * MinimumTransformScale
                ? worldStep / worldUnitsPerLocalUnit
                : transform.TransformDirection(localDirection).normalized;
        }

        private void SetFovProperties()
        {
            SetRenderFloat(Fov, currentFov);
            SetRenderFloat(Points, settings.Raycasts);
            SetRenderFloat(Is2DProperty, Is2D ? 1.0f : 0.0f);
            UpdateMeshBounds();

            if (UsesDecal == false) return;

            bool centered = currentFov > 180.0f;
            SetRenderFloat(ConeCentered, centered ? 1.0f : 0.0f);
            SetRenderFloat(ConeInsetNormalized, 1.0f / Mathf.Max(settings.Range, 0.01f));

            if (centered)
            {
                float diameter = settings.Range * 2.0f;
                ConfigureDecalProjector(diameter, diameter, Vector2.zero);
            }
            else
            {
                float halfFovRadians = currentFov * 0.5f * Mathf.Deg2Rad;
                float width = Mathf.Max(
                    0.01f,
                    settings.Range * 2.0f * Mathf.Sin(halfFovRadians));
                ConfigureDecalProjector(
                    width,
                    settings.Range,
                    new Vector2(0.0f, settings.Range * 0.5f));
            }
        }

        private void SetDistortion(float distortion)
        {
            SetRenderFloat(DistortionAmount, distortion);
        }

        private void SetRange(float range)
        {
            SetRenderFloat(Range, range);
            UpdateMeshBounds();
        }

        private void UpdateMeshBounds()
        {
            if (UsesDecal) return;

            Mesh mesh = meshFilter.sharedMesh;

            // The fan's CPU vertices are zero; all displacement happens in the
            // shader. Lengths can also retract through the one-unit inset, so a
            // radius of at least one is conservative for every FOV and hit value.
            float extent = Mathf.Max(1.0f, settings.Range);
            const float planarThickness = 0.1f;
            Bounds nextBounds = Is2D
                ? new Bounds(
                    Vector3.zero,
                    new Vector3(extent * 2.0f, extent * 2.0f, planarThickness))
                : new Bounds(
                    Vector3.zero,
                    new Vector3(extent * 2.0f, planarThickness, extent * 2.0f));
            if (mesh.bounds != nextBounds)
                mesh.bounds = nextBounds;
        }

        private void ResetHitLengths()
        {
            for (int i = 0; i < lengths.Length; i++)
                lengths[i] = 1.0f;
            for (int i = 0; i < targetLengths.Length; i++)
                targetLengths[i] = 1.0f;
            SetVertLengths();
        }

        private void SetVertLengths()
        {
            if (UsesDecal == false)
            {
                if (reserveShaderLengthCapacity)
                {
                    for (int i = 0; i < shaderLengths.Length; i++)
                        shaderLengths[i] = i < lengths.Length ? lengths[i] : 1.0f;
                    SetRenderFloatArray(VectorLengths, shaderLengths);
                    reserveShaderLengthCapacity = false;
                }
                else
                {
                    SetRenderFloatArray(VectorLengths, lengths);
                }
                return;
            }

            EnsureLengthTexture();
            bool changed = false;
            for (int i = 0; i < lengths.Length; i++)
            {
                byte value = (byte)Mathf.RoundToInt(Mathf.Clamp01(lengths[i]) * 255.0f);
                if (lengthPixels[i].r == value && lengthPixels[i].a == 255) continue;
                lengthPixels[i] = new Color32(value, value, value, 255);
                changed = true;
            }

            if (changed)
            {
                lengthTexture.SetPixels32(lengthPixels);
                lengthTexture.Apply(false, false);
            }

            SetRenderTexture(LengthsTex, lengthTexture);
            SetRenderFloat(LengthTextureWidth, lengthTexture.width);
        }

    }
}
