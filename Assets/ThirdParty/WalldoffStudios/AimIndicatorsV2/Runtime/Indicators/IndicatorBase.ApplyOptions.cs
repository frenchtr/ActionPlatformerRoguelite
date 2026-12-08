using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    public abstract partial class IndicatorBase
    {
        private sealed class ProjectorSnapshot
        {
            public DecalProjector Projector;
            public bool Active;
            public bool Enabled;
            public Material Material;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public Vector3 Size;
            public Vector3 Pivot;
            public Vector2 UvScale;
            public Vector2 UvBias;
            public uint RenderingLayerMask;
            public float DrawDistance;
            public float FadeScale;
            public float FadeFactor;
            public float StartAngleFade;
            public float EndAngleFade;

            public static ProjectorSnapshot Capture(DecalProjector projector)
            {
                return new ProjectorSnapshot
                {
                    Projector = projector,
                    Active = projector.gameObject.activeSelf,
                    Enabled = projector.enabled,
                    Material = projector.material,
                    LocalPosition = projector.transform.localPosition,
                    LocalRotation = projector.transform.localRotation,
                    LocalScale = projector.transform.localScale,
                    Size = projector.size,
                    Pivot = projector.pivot,
                    UvScale = projector.uvScale,
                    UvBias = projector.uvBias,
                    RenderingLayerMask = projector.renderingLayerMask.value,
                    DrawDistance = projector.drawDistance,
                    FadeScale = projector.fadeScale,
                    FadeFactor = projector.fadeFactor,
                    StartAngleFade = projector.startAngleFade,
                    EndAngleFade = projector.endAngleFade,
                };
            }

            public void Restore()
            {
                if (Projector == null)
                {
                    throw new MissingReferenceException(
                        "A DecalProjector captured for ApplyOptions rollback was destroyed.");
                }

                Projector.transform.localPosition = LocalPosition;
                Projector.transform.localRotation = LocalRotation;
                Projector.transform.localScale = LocalScale;
                Projector.size = Size;
                Projector.pivot = Pivot;
                Projector.uvScale = UvScale;
                Projector.uvBias = UvBias;
                Projector.renderingLayerMask = RenderingLayerMask;
                Projector.drawDistance = DrawDistance;
                Projector.fadeScale = FadeScale;
                Projector.fadeFactor = FadeFactor;
                Projector.startAngleFade = StartAngleFade;
                Projector.endAngleFade = EndAngleFade;
                Projector.material = Material;
                if (Projector.gameObject.activeSelf != Active)
                    Projector.gameObject.SetActive(Active);
                Projector.enabled = Enabled;
            }
        }

        private sealed class ApplyOptionsSnapshot
        {
            public string Name;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public bool Is2D;
            public string SettingsJson;
            public Transform EndPointTarget;
            public Vector3 EndPointLocalPosition;
            public Quaternion EndPointLocalRotation;
            public Vector3 EndPointLocalScale;
            public Material MeshMaterial;
            public bool MeshRendererEnabled;
            public MaterialPropertyBlock PropertyBlock;
            public Mesh Mesh;
            public Bounds MeshBounds;
            public Mesh GeneratedMesh;
            public Material OwnedDecalMaterial;
            public Material OwnedDecalMaterialBackup;
            public DecalProjector DecalProjector;
            public ProjectorSnapshot[] Projectors;
            public bool KeywordsPrepared;
            public bool RenderBackendPrepared;
            public bool PreparedDecalMode;
            public bool DecalProjectorPrepared;
            public float CurrentFillAmount;
            public bool FillAmountInitialized;
            public object DerivedState;
        }

        private bool deferOwnedResourceDestruction;
        private readonly List<UnityEngine.Object> deferredOwnedResources =
            new List<UnityEngine.Object>();

        /// <summary>
        /// Applies code-friendly overrides and refreshes an initialized indicator.
        /// Prospective backend/material/2D validation completes before mutation, and
        /// an expected later refresh failure restores the prior renderer state.
        /// Geometry-affecting changes are handled by each built-in implementation;
        /// the mesh/decal backend can also be changed at runtime.
        /// </summary>
        public void ApplyOptions(IndicatorOptions options)
        {
            SetIndicatorType();

            bool prospectiveIs2D = options.Is2D ?? Is2D;
            bool prospectiveUseDecal = options.UseDecal ?? settings.UseDecal;
            ValidateProspectiveOptions(
                prospectiveUseDecal,
                prospectiveIs2D,
                options.Material);

            // No observable state changes occur before all expected validation has
            // succeeded. The snapshot/deferred-release guard also makes a later
            // backend or geometry failure restore the previous renderer state.
            ApplyOptionsSnapshot snapshot = CaptureApplyOptionsSnapshot();
            Transform createdDefaultEndPoint = null;
            BeginDeferredOwnedResourceDestruction();
            try
            {
                if (string.IsNullOrWhiteSpace(options.Name) == false)
                    gameObject.name = options.Name;
                if (options.LocalPosition.HasValue)
                    transform.localPosition = options.LocalPosition.Value;
                if (options.LocalRotation.HasValue)
                    transform.localRotation = options.LocalRotation.Value;
                if (options.LocalScale.HasValue)
                    transform.localScale = options.LocalScale.Value;
                Is2D = prospectiveIs2D;

                settings.Apply(options);

                if (IndicatorType == IndicatorType.PARABOLIC &&
                    settings.EndPointTarget == null)
                {
                    if (initialized)
                    {
                        throw new MissingReferenceException(
                            $"{GetType().Name} '{name}' requires its endpoint target, " +
                            "but that target was destroyed. Do not destroy indicator-owned " +
                            "children independently.");
                    }

                    createdDefaultEndPoint = settings.CreateDefaultEndPointTarget();
                    RequiredReference.Alive(
                        createdDefaultEndPoint,
                        this,
                        nameof(IndicatorSettings.EndPointTarget));
                }

                if (initialized)
                {
                    bool backendChanged = renderBackendPrepared == false ||
                                          preparedDecalMode != settings.UseDecal;
                    if (backendChanged)
                    {
                        PrepareRenderBackend(options.Material, true);
                    }
                    else if (options.Material != null)
                    {
                        SetRendererMaterial(options.Material);
                    }

                    OnValuesUpdated();
                }
                else if (options.Material != null)
                {
                    // The factory and pre-initialization callers stage the source here.
                    meshRenderer.sharedMaterial = options.Material;
                }

                CommitDeferredOwnedResourceDestruction();
                DisposeApplyOptionsSnapshot(snapshot);
            }
            catch
            {
                CancelDeferredOwnedResourceDestruction();
                try
                {
                    RestoreApplyOptionsSnapshot(snapshot, createdDefaultEndPoint);
                }
                finally
                {
                    DisposeApplyOptionsSnapshot(snapshot);
                }
                throw;
            }
        }

        private void ValidateProspectiveOptions(
            bool useDecal,
            bool is2D,
            Material materialOverride)
        {
            IndicatorDecalUtility.ValidateConfiguration(IndicatorType, useDecal, is2D);

            if (materialOverride != null)
            {
                bool isDecalMaterial =
                    IndicatorDecalUtility.IsDecalMaterial(materialOverride);
                if (useDecal && isDecalMaterial == false)
                {
                    throw new ArgumentException(
                        $"Material '{materialOverride.name}' is not a valid URP decal material.",
                        nameof(materialOverride));
                }
                if (useDecal == false && isDecalMaterial)
                {
                    throw new ArgumentException(
                        $"Material '{materialOverride.name}' is a URP decal material and " +
                        "cannot be used by the mesh backend.",
                        nameof(materialOverride));
                }
            }

            if (useDecal == false)
            {
                bool switchingToMesh = initialized &&
                                       (renderBackendPrepared == false ||
                                        preparedDecalMode);
                if (switchingToMesh)
                {
                    Material meshSource = materialOverride;
                    if (meshSource == null &&
                        IndicatorDecalUtility.IsDecalMaterial(
                            meshRenderer.sharedMaterial) == false)
                    {
                        meshSource = meshRenderer.sharedMaterial;
                    }
                    if (meshSource == null && DefaultMaterialType.HasValue)
                    {
                        meshSource = FallbackMaterialProvider.GetMaterial(
                            DefaultMaterialType.Value);
                    }
                    if (meshSource == null)
                    {
                        throw new InvalidOperationException(
                            $"No valid mesh material is available for {IndicatorType}. " +
                            "Supply one through IndicatorOptions.Material.");
                    }
                }
                return;
            }

            Material source = materialOverride;
            if (source == null && renderBackendPrepared && preparedDecalMode)
                source = ownedDecalMaterial;
            if (source == null && renderBackendPrepared == false &&
                IndicatorDecalUtility.IsDecalMaterial(meshRenderer.sharedMaterial))
            {
                source = meshRenderer.sharedMaterial;
            }
            if (source == null && DefaultMaterialType.HasValue)
                source = FallbackMaterialProvider.GetDecalMaterial(DefaultMaterialType.Value);

            if (IndicatorDecalUtility.IsDecalMaterial(source) == false)
            {
                throw new InvalidOperationException(
                    $"No valid URP decal material is available for {IndicatorType}.");
            }
        }

        private ApplyOptionsSnapshot CaptureApplyOptionsSnapshot()
        {
            var propertyBlock = new MaterialPropertyBlock();
            meshRenderer.GetPropertyBlock(propertyBlock);
            DecalProjector[] projectors = GetComponentsInChildren<DecalProjector>(true);
            var projectorSnapshots = new ProjectorSnapshot[projectors.Length];
            for (int i = 0; i < projectors.Length; i++)
                projectorSnapshots[i] = ProjectorSnapshot.Capture(projectors[i]);

            return new ApplyOptionsSnapshot
            {
                Name = gameObject.name,
                LocalPosition = transform.localPosition,
                LocalRotation = transform.localRotation,
                LocalScale = transform.localScale,
                Is2D = Is2D,
                SettingsJson = JsonUtility.ToJson(settings),
                EndPointTarget = settings.EndPointTarget,
                EndPointLocalPosition = settings.EndPointTarget != null
                    ? settings.EndPointTarget.localPosition
                    : Vector3.zero,
                EndPointLocalRotation = settings.EndPointTarget != null
                    ? settings.EndPointTarget.localRotation
                    : Quaternion.identity,
                EndPointLocalScale = settings.EndPointTarget != null
                    ? settings.EndPointTarget.localScale
                    : Vector3.one,
                MeshMaterial = meshRenderer.sharedMaterial,
                MeshRendererEnabled = meshRenderer.enabled,
                PropertyBlock = propertyBlock,
                Mesh = meshFilter.sharedMesh,
                MeshBounds = meshFilter.sharedMesh != null
                    ? meshFilter.sharedMesh.bounds
                    : default,
                GeneratedMesh = generatedMesh,
                OwnedDecalMaterial = ownedDecalMaterial,
                OwnedDecalMaterialBackup = ownedDecalMaterial != null
                    ? new Material(ownedDecalMaterial)
                    {
                        hideFlags = HideFlags.HideAndDontSave,
                    }
                    : null,
                DecalProjector = decalProjector,
                Projectors = projectorSnapshots,
                KeywordsPrepared = keywordsPrepared,
                RenderBackendPrepared = renderBackendPrepared,
                PreparedDecalMode = preparedDecalMode,
                DecalProjectorPrepared = decalProjectorPrepared,
                CurrentFillAmount = currentFillAmount,
                FillAmountInitialized = fillAmountInitialized,
                DerivedState = CaptureDerivedApplyOptionsState(),
            };
        }

        private void RestoreApplyOptionsSnapshot(
            ApplyOptionsSnapshot snapshot,
            Transform createdDefaultEndPoint)
        {
            Mesh currentGeneratedMesh = generatedMesh;
            Material currentOwnedDecalMaterial = ownedDecalMaterial;
            if (currentGeneratedMesh != null &&
                currentGeneratedMesh != snapshot.GeneratedMesh)
            {
                DestroyRuntimeObject(currentGeneratedMesh);
            }
            if (currentOwnedDecalMaterial != null &&
                currentOwnedDecalMaterial != snapshot.OwnedDecalMaterial)
            {
                DestroyRuntimeObject(currentOwnedDecalMaterial);
            }

            var retainedProjectors = new HashSet<DecalProjector>();
            for (int i = 0; i < snapshot.Projectors.Length; i++)
                retainedProjectors.Add(snapshot.Projectors[i].Projector);
            DecalProjector[] currentProjectors =
                GetComponentsInChildren<DecalProjector>(true);
            for (int i = 0; i < currentProjectors.Length; i++)
            {
                if (retainedProjectors.Contains(currentProjectors[i]) == false)
                    DestroyRollbackCreatedProjector(currentProjectors[i]);
            }

            JsonUtility.FromJsonOverwrite(snapshot.SettingsJson, settings);
            settings.EndPointTarget = snapshot.EndPointTarget;
            if (snapshot.EndPointTarget != null)
            {
                snapshot.EndPointTarget.localPosition = snapshot.EndPointLocalPosition;
                snapshot.EndPointTarget.localRotation = snapshot.EndPointLocalRotation;
                snapshot.EndPointTarget.localScale = snapshot.EndPointLocalScale;
            }
            if (createdDefaultEndPoint != null)
                DestroyRuntimeObject(createdDefaultEndPoint.gameObject);

            gameObject.name = snapshot.Name;
            transform.localPosition = snapshot.LocalPosition;
            transform.localRotation = snapshot.LocalRotation;
            transform.localScale = snapshot.LocalScale;
            Is2D = snapshot.Is2D;

            generatedMesh = snapshot.GeneratedMesh;
            ownedDecalMaterial = snapshot.OwnedDecalMaterial;
            if (ownedDecalMaterial != null &&
                snapshot.OwnedDecalMaterialBackup != null)
            {
                ownedDecalMaterial.CopyPropertiesFromMaterial(
                    snapshot.OwnedDecalMaterialBackup);
            }
            decalProjector = snapshot.DecalProjector;
            keywordsPrepared = snapshot.KeywordsPrepared;
            renderBackendPrepared = snapshot.RenderBackendPrepared;
            preparedDecalMode = snapshot.PreparedDecalMode;
            decalProjectorPrepared = snapshot.DecalProjectorPrepared;
            currentFillAmount = snapshot.CurrentFillAmount;
            fillAmountInitialized = snapshot.FillAmountInitialized;
            meshFilter.sharedMesh = snapshot.Mesh;
            if (snapshot.Mesh != null) snapshot.Mesh.bounds = snapshot.MeshBounds;
            meshRenderer.sharedMaterial = snapshot.MeshMaterial;
            meshRenderer.enabled = snapshot.MeshRendererEnabled;
            meshRenderer.SetPropertyBlock(snapshot.PropertyBlock);
            for (int i = 0; i < snapshot.Projectors.Length; i++)
                snapshot.Projectors[i].Restore();

            RestoreDerivedApplyOptionsState(snapshot.DerivedState);
        }

        /// <summary>
        /// Captures non-serialized runtime caches owned by a derived indicator so a
        /// failed <see cref="ApplyOptions"/> can restore them with the base state.
        /// Implementations should return an immutable snapshot or cloned data.
        /// </summary>
        protected virtual object CaptureDerivedApplyOptionsState() => null;

        /// <summary>Restores the state returned by <see cref="CaptureDerivedApplyOptionsState"/>.</summary>
        protected virtual void RestoreDerivedApplyOptionsState(object state)
        {
        }

        private static void DisposeApplyOptionsSnapshot(
            ApplyOptionsSnapshot snapshot)
        {
            if (snapshot.OwnedDecalMaterialBackup != null)
                DestroyRuntimeObject(snapshot.OwnedDecalMaterialBackup);
        }

        private void BeginDeferredOwnedResourceDestruction()
        {
            deferredOwnedResources.Clear();
            deferOwnedResourceDestruction = true;
        }

        private void CommitDeferredOwnedResourceDestruction()
        {
            deferOwnedResourceDestruction = false;
            for (int i = 0; i < deferredOwnedResources.Count; i++)
            {
                UnityEngine.Object resource = deferredOwnedResources[i];
                if (resource == generatedMesh || resource == ownedDecalMaterial)
                    continue;
                DestroyRuntimeObject(resource);
            }
            deferredOwnedResources.Clear();
        }

        private void CancelDeferredOwnedResourceDestruction()
        {
            deferOwnedResourceDestruction = false;
            deferredOwnedResources.Clear();
        }

        protected void ReleaseOwnedRuntimeObject(UnityEngine.Object value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            if (deferOwnedResourceDestruction)
            {
                if (deferredOwnedResources.Contains(value) == false)
                    deferredOwnedResources.Add(value);
                return;
            }

            DestroyRuntimeObject(value);
        }

        private void DestroyRollbackCreatedProjector(DecalProjector projector)
        {
            projector = RequiredReference.Alive(projector, this, nameof(projector));

            projector.enabled = false;
            projector.material = null;
            GameObject projectorObject = projector.gameObject;
            if (projectorObject == gameObject)
            {
                // Third-party indicators may add a projector to their own object.
                // Destroy only that newly added component, never the indicator.
                DestroyRuntimeObject(projector);
                return;
            }

            if (projectorObject.activeSelf) projectorObject.SetActive(false);
            // Destroy is deferred in Play Mode. Remove the rejected projector from
            // this hierarchy immediately so EnsureDecalProjector cannot rediscover
            // an object that is already queued for destruction on a same-frame retry.
            projector.transform.SetParent(null, true);
            DestroyRuntimeObject(projectorObject);
        }

    }
}
