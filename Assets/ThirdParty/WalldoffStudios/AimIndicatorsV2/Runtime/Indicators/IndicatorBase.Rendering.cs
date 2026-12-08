using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    public abstract partial class IndicatorBase
    {
        /// <summary>
        /// Configures the footprint in the projector's local XY plane. The
        /// projection volume is centered vertically around the indicator so ramps
        /// and terrain both above and below its origin can receive the decal.
        /// </summary>
        protected void ConfigureDecalProjector(
            float width,
            float length,
            Vector2 footprintPivot)
        {
            ConfigureDecalProjector(decalProjector, width, length, footprintPivot);
        }

        /// <summary>Configures an additional projector owned by a derived indicator.</summary>
        protected void ConfigureDecalProjector(
            DecalProjector projector,
            float width,
            float length,
            Vector2 footprintPivot)
        {
            if (UsesDecal == false) return;

            Vector3 size = new Vector3(
                Mathf.Max(0.01f, width),
                Mathf.Max(0.01f, length),
                settings.DecalProjectionDepth);
            Vector3 pivot = new Vector3(footprintPivot.x, footprintPivot.y, 0.0f);

            if (projector.size != size) projector.size = size;
            if (projector.pivot != pivot) projector.pivot = pivot;
        }

        /// <summary>
        /// True when this 3D indicator should solve obstacle casts along sampled
        /// walkable surfaces instead of its original flat local plane.
        /// </summary>
        protected bool UsesSurfaceFollowing =>
            Is2D == false && Settings.FollowSurface && Settings.SurfaceMask.value != 0;

        /// <summary>Runs one obstacle cast along a sampled walkable-surface profile.</summary>
        protected bool TryCastAlongSurface(
            Vector3 origin,
            Vector3 direction,
            float maxDistance,
            out float hitDistance,
            out Vector3 hitPoint,
            out Vector3 hitNormal)
        {
            return surfacePathSolver.TryCast(
                transform,
                settings,
                origin,
                direction,
                maxDistance,
                out hitDistance,
                out hitPoint,
                out hitNormal,
                out _);
        }

        /// <summary>
        /// Surface-profile cast variant that also identifies the blocking collider.
        /// This lets reflection solvers resolve ambiguous edge normals without a
        /// second global physics query.
        /// </summary>
        protected bool TryCastAlongSurface(
            Vector3 origin,
            Vector3 direction,
            float maxDistance,
            out float hitDistance,
            out Vector3 hitPoint,
            out Vector3 hitNormal,
            out Collider hitCollider)
        {
            return surfacePathSolver.TryCast(
                transform,
                settings,
                origin,
                direction,
                maxDistance,
                out hitDistance,
                out hitPoint,
                out hitNormal,
                out hitCollider);
        }

        /// <summary>Moves a path sample onto the configured walkable surface.</summary>
        protected bool TryProjectToSurface(
            Vector3 point,
            out Vector3 surfacePoint,
            out Vector3 surfaceNormal)
        {
            return surfacePathSolver.TryProject(
                transform,
                settings,
                point,
                out surfacePoint,
                out surfaceNormal);
        }

        /// <summary>The one material instance shared by this indicator's projectors.</summary>
        protected Material OwnedDecalMaterial => ownedDecalMaterial;

        /// <summary>Creates a pooled child projector that shares this indicator's material.</summary>
        protected DecalProjector CreateAdditionalDecalProjector(string objectName)
        {
            DecalProjector projector = CreateDecalProjectorObject(objectName);
            projector.material = ownedDecalMaterial;
            ApplyDecalProjectorSettings(projector);
            return projector;
        }

        protected void SetRenderFloat(int propertyId, float value)
        {
            if (UsesDecal)
            {
                ownedDecalMaterial.SetFloat(propertyId, value);
                return;
            }

            meshRenderer.GetPropertyBlock(matPropertyBlock);
            matPropertyBlock.SetFloat(propertyId, value);
            meshRenderer.SetPropertyBlock(matPropertyBlock);
        }

        protected void SetRenderTexture(int propertyId, Texture texture)
        {
            if (UsesDecal)
            {
                ownedDecalMaterial.SetTexture(propertyId, texture);
                return;
            }

            meshRenderer.GetPropertyBlock(matPropertyBlock);
            matPropertyBlock.SetTexture(propertyId, texture);
            meshRenderer.SetPropertyBlock(matPropertyBlock);
        }

        protected void SetRenderColor(int propertyId, Color value)
        {
            if (UsesDecal)
            {
                ownedDecalMaterial.SetColor(propertyId, value);
                return;
            }

            meshRenderer.GetPropertyBlock(matPropertyBlock);
            matPropertyBlock.SetColor(propertyId, value);
            meshRenderer.SetPropertyBlock(matPropertyBlock);
        }

        /// <summary>
        /// Writes an array without clearing the renderer's property block. Unity
        /// retains the first assigned length, so callers whose detail can grow must
        /// pass a fixed-capacity backing array on every call.
        /// </summary>
        protected void SetRenderFloatArray(int propertyId, float[] values)
        {
            if (UsesDecal)
            {
                ownedDecalMaterial.SetFloatArray(propertyId, values);
                return;
            }

            meshRenderer.GetPropertyBlock(matPropertyBlock);
            matPropertyBlock.SetFloatArray(propertyId, values);
            meshRenderer.SetPropertyBlock(matPropertyBlock);
        }

        /// <summary>
        /// Writes an array without clearing unrelated renderer properties. Callers
        /// with runtime-variable topology must reserve their shader's full capacity.
        /// </summary>
        protected void SetRenderVectorArray(int propertyId, Vector4[] values)
        {
            if (UsesDecal)
            {
                ownedDecalMaterial.SetVectorArray(propertyId, values);
                return;
            }

            meshRenderer.GetPropertyBlock(matPropertyBlock);
            matPropertyBlock.SetVectorArray(propertyId, values);
            meshRenderer.SetPropertyBlock(matPropertyBlock);
        }

        /// <summary>
        /// Reserves an MPB vector property's full shader capacity on its first upload,
        /// then uses the active values directly on later updates.
        /// </summary>
        protected void SetRenderVectorArrayWithCapacity(
            int propertyId,
            Vector4[] values,
            Vector4[] capacityBuffer,
            ref bool reserveFullCapacity)
        {
            if (reserveFullCapacity)
            {
                Array.Clear(capacityBuffer, 0, capacityBuffer.Length);
                Array.Copy(
                    values,
                    capacityBuffer,
                    Mathf.Min(values.Length, capacityBuffer.Length));
                SetRenderVectorArray(propertyId, capacityBuffer);
                reserveFullCapacity = false;
                return;
            }

            SetRenderVectorArray(propertyId, values);
        }

        /// <summary>
        /// Records the mesh currently assigned by a type-specific mesh generator and
        /// releases the previous generated instance when geometry is rebuilt.
        /// </summary>
        protected void TrackGeneratedMesh()
        {
            Mesh nextMesh = meshFilter.sharedMesh;
            if (generatedMesh != null && generatedMesh != nextMesh)
            {
                ReleaseOwnedRuntimeObject(generatedMesh);
            }

            generatedMesh = nextMesh;
        }

        private void CaptureMainTextureForDecal()
        {
            if (settings.MainTex != null) return;

            meshRenderer.GetPropertyBlock(matPropertyBlock);
            Texture sourceTexture = matPropertyBlock.GetTexture(MainTex);
            Material sourceMaterial = meshRenderer.sharedMaterial;
            if (sourceTexture == null && sourceMaterial != null &&
                sourceMaterial.HasProperty(MainTex))
            {
                sourceTexture = sourceMaterial.GetTexture(MainTex);
            }

            if (sourceTexture is Texture2D texture)
            {
                settings.MainTex = texture;
            }
        }

        private void PrepareRenderBackend(Material materialOverride = null, bool force = false)
        {
            bool useDecal = settings.UseDecal;
            if (useDecal && materialOverride == null)
            {
                CaptureMainTextureForDecal();
            }

            if (force == false && renderBackendPrepared && preparedDecalMode == useDecal)
            {
                if (materialOverride != null) SetRendererMaterial(materialOverride);
                ApplyDecalProjectorSettings();
                return;
            }

            bool wasVisible = renderBackendPrepared ? IsVisible : meshRenderer.enabled;
            keywordsPrepared = false;

            if (useDecal)
            {
                if (Application.isBatchMode == false &&
                    WarningState.WarnedAboutMissingDecalFeature == false &&
                    IndicatorDecalUtility.HasActiveDecalRendererFeature() == false)
                {
                    WarningState.WarnedAboutMissingDecalFeature = true;
                    Debug.LogWarning(
                        "Aim Indicators V2 created a decal indicator, but the active " +
                        "URP asset has no enabled Decal Renderer Feature. Run Tools > " +
                        "Walldoff Studios > Aim Indicators V2 > Setup Asset > Configure " +
                        "URP Decals (DBuffer Quality).",
                        this);
                }

                Material source = materialOverride;
                if (source == null && renderBackendPrepared == false &&
                    IndicatorDecalUtility.IsDecalMaterial(meshRenderer.sharedMaterial))
                {
                    source = meshRenderer.sharedMaterial;
                }
                if (source == null && DefaultMaterialType.HasValue)
                {
                    source = FallbackMaterialProvider.GetDecalMaterial(
                        DefaultMaterialType.Value);
                }
                if (IndicatorDecalUtility.IsDecalMaterial(source) == false)
                {
                    throw new InvalidOperationException(
                        $"No valid URP decal material is available for {IndicatorType}.");
                }

                EnsureDecalProjector();
                preparedDecalMode = true;
                renderBackendPrepared = true;
                AssignOwnedDecalMaterial(source);
                ApplyDecalProjectorSettings();
                meshRenderer.enabled = false;
                if (wasVisible && decalProjector.gameObject.activeSelf == false)
                    decalProjector.gameObject.SetActive(true);
                decalProjector.enabled = wasVisible;
                if (wasVisible == false && decalProjector.gameObject.activeSelf)
                    decalProjector.gameObject.SetActive(false);
            }
            else
            {
                Material source = materialOverride;
                if (source == null &&
                    IndicatorDecalUtility.IsDecalMaterial(meshRenderer.sharedMaterial) == false)
                {
                    source = meshRenderer.sharedMaterial;
                }
                if (source == null && DefaultMaterialType.HasValue)
                {
                    source = FallbackMaterialProvider.GetMaterial(
                        DefaultMaterialType.Value);
                }

                if (decalProjectorPrepared)
                {
                    DecalProjector projector = decalProjector;
                    projector.enabled = false;
                    projector.material = null;
                    if (projector.gameObject.activeSelf)
                        projector.gameObject.SetActive(false);
                }
                DestroyOwnedDecalMaterial();
                if (source == null && DefaultMaterialType.HasValue)
                {
                    throw new InvalidOperationException(
                        $"No valid mesh material is available for {IndicatorType}.");
                }
                meshRenderer.sharedMaterial = source;
                preparedDecalMode = false;
                renderBackendPrepared = true;
                meshRenderer.enabled = wasVisible;
                PrepareKeywords();
            }
        }

        private void EnsureDecalProjector()
        {
            if (decalProjectorPrepared) return;

            DecalProjector[] projectors = GetComponentsInChildren<DecalProjector>(true);
            for (int i = 0; i < projectors.Length; i++)
            {
                if (projectors[i].transform.parent == transform)
                {
                    decalProjector = projectors[i];
                    break;
                }
            }

            if (decalProjector == null)
                decalProjector = CreateDecalProjectorObject(DecalProjectorObjectName);

            if (decalProjector == null)
            {
                throw new InvalidOperationException(
                    $"{GetType().Name} '{name}' could not create its DecalProjector.");
            }
            decalProjectorPrepared = true;
        }

        private DecalProjector CreateDecalProjectorObject(string objectName)
        {
            if (string.IsNullOrWhiteSpace(objectName))
                throw new ArgumentException("A projector name is required.", nameof(objectName));

            var projectorObject = new GameObject(objectName);
            Transform projectorTransform = projectorObject.transform;
            projectorTransform.SetParent(transform, false);
            projectorTransform.localPosition = Vector3.zero;
            projectorTransform.localRotation = Quaternion.Euler(90.0f, 0.0f, 0.0f);
            projectorTransform.localScale = Vector3.one;
            return RequiredReference.Alive(
                projectorObject.AddComponent<DecalProjector>(),
                this,
                nameof(DecalProjector));
        }

        private void ApplyDecalProjectorSettings()
        {
            if (UsesDecal == false) return;
            ApplyDecalProjectorSettings(decalProjector);
        }

        /// <summary>Applies shared projection, fade, and material settings.</summary>
        protected void ApplyDecalProjectorSettings(DecalProjector projector)
        {
            bool renderingLayerChanged = projector.renderingLayerMask.value !=
                                         settings.DecalRenderingLayerMask.value;
            if (renderingLayerChanged)
                projector.renderingLayerMask = settings.DecalRenderingLayerMask;

            if (projector.scaleMode != DecalScaleMode.InheritFromHierarchy)
                projector.scaleMode = DecalScaleMode.InheritFromHierarchy;
            if (Mathf.Approximately(projector.drawDistance, settings.DecalDrawDistance) == false)
                projector.drawDistance = settings.DecalDrawDistance;
            if (Mathf.Approximately(projector.fadeScale, settings.DecalFadeStart) == false)
                projector.fadeScale = settings.DecalFadeStart;
            if (Mathf.Approximately(projector.startAngleFade,
                    settings.DecalAngleFadeStart) == false)
            {
                projector.startAngleFade = settings.DecalAngleFadeStart;
            }
            if (Mathf.Approximately(projector.endAngleFade,
                    settings.DecalAngleFadeEnd) == false)
            {
                projector.endAngleFade = settings.DecalAngleFadeEnd;
            }
            if (projector.uvScale != Vector2.one) projector.uvScale = Vector2.one;
            if (projector.uvBias != Vector2.zero) projector.uvBias = Vector2.zero;

            Vector3 size = projector.size;
            if (Mathf.Approximately(size.z, settings.DecalProjectionDepth) == false)
            {
                size.z = settings.DecalProjectionDepth;
                projector.size = size;
            }

            if (renderingLayerChanged)
            {
                // URP 17's renderingLayerMask setter does not notify its decal
                // entity cache. Reapplying fadeFactor triggers the normal property
                // refresh without disabling or reallocating the projector.
                projector.fadeFactor = projector.fadeFactor;
            }
        }

        private void AssignOwnedDecalMaterial(Material source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            DecalProjector projector = decalProjector;
            if (source == ownedDecalMaterial)
            {
                projector.material = ownedDecalMaterial;
                return;
            }

            Material nextMaterial = new Material(source)
            {
                name = $"{source.name} ({name})",
                hideFlags = HideFlags.HideAndDontSave,
                enableInstancing = true,
            };

            Material previous = ownedDecalMaterial;
            ownedDecalMaterial = nextMaterial;
            projector.material = ownedDecalMaterial;
            if (previous != null) ReleaseOwnedRuntimeObject(previous);
        }

        private void DestroyOwnedDecalMaterial()
        {
            if (ownedDecalMaterial == null) return;
            ReleaseOwnedRuntimeObject(ownedDecalMaterial);
            ownedDecalMaterial = null;
        }

        private void DestroyGeneratedMesh()
        {
            if (generatedMesh == null) return;
            ReleaseOwnedRuntimeObject(generatedMesh);
            generatedMesh = null;
        }

    }
}
