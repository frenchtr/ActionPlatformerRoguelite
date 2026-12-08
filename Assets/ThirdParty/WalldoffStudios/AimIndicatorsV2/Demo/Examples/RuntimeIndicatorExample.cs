using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Examples
{
    /// <summary>Attach to an empty aim origin. Public methods also work with UI events.</summary>
    public sealed class RuntimeIndicatorExample : MonoBehaviour
    {
        [SerializeField] private Transform aimOrigin;
        [Tooltip("Optional. New indicators are registered here for group commands.")]
        [SerializeField] private IndicatorController group;
        [Tooltip("Layers containing the walls a bouncing line should reflect from.")]
        [SerializeField] private LayerMask obstacleMask;
        private IndicatorBase current;

        public IndicatorBase Current => current;

        private void Start()
        {
            if (aimOrigin == null) aimOrigin = transform;
            CreateCone();
        }

        public void CreateCone() => Replace(IndicatorType.CONE);
        public void CreateLine() => Replace(IndicatorType.LINE);
        public void CreateBouncingLine() => Replace(IndicatorType.LINE_BOUNCE);

        private void Replace(IndicatorType type)
        {
            RemoveIndicator();
            if (aimOrigin == null) aimOrigin = transform;
            var options = new IndicatorOptions
            {
                Range = 12f, FOV = 70f, MeshWidth = 1.5f,
                MainColor = Color.cyan, FillColor = Color.yellow,
                AlwaysDisplayIndicator = false,
                UseHitDetection = type == IndicatorType.LINE_BOUNCE,
                ObstacleMask = obstacleMask,
                LocalPosition = new Vector3(0f, 0.05f, 0f),
            };
            current = group != null
                ? group.CreateIndicator(aimOrigin, type, options)
                : (IndicatorBase)IndicatorFactory.CreateIndicator(aimOrigin, type, options);
            current.ToggleAim(true);
        }

        public void ShowIndicator() { if (current != null) current.ToggleAim(true); }
        public void HideIndicator() { if (current != null) current.ToggleAim(false); }
        public void SetCharge(float amount) { if (current != null) current.SetFillAmount(amount); }
        public void PlayFill() { if (current != null) current.AnimateFillAmount(); }
        public void SetConeAngle(float degrees)
        {
            if (current is ConeIndicator cone) cone.SetFOV(degrees);
        }

        public void MakeRedAndLonger()
        {
            if (current != null)
                current.ApplyOptions(new IndicatorOptions { MainColor = Color.red, Range = 20f });
        }

        // Pass a world-space point from AI, a cursor raycast, or your targeting system.
        public void AimAt(Vector3 worldPoint)
        {
            if (aimOrigin == null) return;
            Vector3 direction = worldPoint - aimOrigin.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
                aimOrigin.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        public void RemoveIndicator()
        {
            if (current == null) return;
            // Unregister before destroying a controller-owned indicator.
            if (group != null) group.UnregisterIndicator(current);
            current.gameObject.SetActive(false); // Destroy completes at the end of the frame.
            Destroy(current.gameObject);
            current = null;
        }

        private void OnDestroy() => RemoveIndicator();
    }
}
