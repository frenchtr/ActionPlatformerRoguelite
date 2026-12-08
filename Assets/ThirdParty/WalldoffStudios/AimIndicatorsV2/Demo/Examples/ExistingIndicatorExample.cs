using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Examples
{
    /// <summary>Controls a scene-authored indicator; it does not own or delete it.</summary>
    public sealed class ExistingIndicatorExample : MonoBehaviour
    {
        [SerializeField] private IndicatorBase indicator;

        private void Start()
        {
            if (indicator == null)
            {
                Debug.LogWarning("Drag an indicator from the Hierarchy into Indicator.", this);
                return;
            }
            // Awake has injected dependencies. Initialize is safe to call repeatedly.
            indicator.Initialize();
            indicator.ApplyOptions(new IndicatorOptions { AlwaysDisplayIndicator = false });
            ShowIndicator();
        }

        public void ShowIndicator() { if (Ready()) indicator.ToggleAim(true); }
        public void HideIndicator() { if (Ready()) indicator.ToggleAim(false); }
        public void SetCharge(float amount) { if (Ready()) indicator.SetFillAmount(amount); }
        public void SetConeAngle(float degrees)
        {
            if (Ready() && indicator is ConeIndicator cone) cone.SetFOV(degrees);
        }
        public void MakeRedAndLonger()
        {
            if (Ready()) indicator.ApplyOptions(new IndicatorOptions { MainColor = Color.red, Range = 20f });
        }
        private bool Ready() => indicator != null && indicator.IsInitialized;
    }
}
