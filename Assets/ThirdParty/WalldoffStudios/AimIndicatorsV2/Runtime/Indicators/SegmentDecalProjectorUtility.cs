using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WalldoffStudios.AimIndicatorsV2
{
    /// <summary>Shared visibility and cleanup operations for pooled path projectors.</summary>
    internal static class SegmentDecalProjectorUtility
    {
        public static void SetVisibility(
            DecalProjector[] projectors,
            int activeCount,
            bool visible)
        {
            for (int index = 0; index < activeCount; index++)
            {
                DecalProjector projector = projectors[index];

                if (visible)
                {
                    if (projector.gameObject.activeSelf == false)
                        projector.gameObject.SetActive(true);
                    projector.enabled = true;
                }
                else
                {
                    projector.enabled = false;
                    if (projector.gameObject.activeSelf)
                        projector.gameObject.SetActive(false);
                }
            }
        }

        public static void DeactivateFrom(
            DecalProjector[] projectors,
            int startIndex,
            bool clearMaterial = true)
        {
            for (int index = startIndex; index < projectors.Length; index++)
            {
                DecalProjector projector = projectors[index];
                if (ReferenceEquals(projector, null)) continue;
                Deactivate(projector, clearMaterial);
            }
        }

        public static void Deactivate(
            DecalProjector projector,
            bool clearMaterial = true)
        {
            projector.enabled = false;
            if (clearMaterial) projector.material = null;
            if (projector.gameObject.activeSelf)
                projector.gameObject.SetActive(false);
        }
    }
}
