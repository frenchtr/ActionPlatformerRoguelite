using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Examples
{
    /// <summary>A mesh arc plus an independently controlled landing marker.</summary>
    public sealed class GrenadePreviewExample : MonoBehaviour
    {
        [SerializeField] private Transform aimOrigin;
        [SerializeField] private bool useTerrainDecal;
        private ParabolicIndicator arc;
        private TargetIndicator marker;
        public Vector3 LandingPoint => arc != null ? arc.EndPointWorld : transform.position;

        private void Start()
        {
            if (aimOrigin == null) aimOrigin = transform;
            arc = IndicatorFactory.CreateParabolic(aimOrigin, new IndicatorOptions
            {
                Range = 15f, Height = 5f, MeshWidth = 0.8f,
                MainColor = Color.cyan, UseHitDetection = false,
            });
            marker = IndicatorFactory.CreateTarget(aimOrigin, new IndicatorOptions
            {
                RadialSize = 4f, MainColor = Color.yellow,
                UseDecal = useTerrainDecal, DecalProjectionDepth = 12f,
            });
            arc.ToggleAim(true);
            marker.ToggleAim(true);
        }

        private void LateUpdate()
        {
            if (arc != null && marker != null)
                marker.transform.position = arc.EndPointWorld + Vector3.up * 0.03f;
        }

        // Connect a UI Slider (0..1) to this method for a distance preview.
        public void SetThrowDistance(float normalizedDistance)
        {
            if (arc != null) arc.UpdateAim(new Vector2(0f, Mathf.Clamp01(normalizedDistance)));
        }

        private void OnDestroy()
        {
            if (arc != null) Destroy(arc.gameObject);
            if (marker != null) Destroy(marker.gameObject);
        }
    }
}
