using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Examples
{
    /// <summary>Attach beside RuntimeIndicatorExample and assign the target to follow.</summary>
    [RequireComponent(typeof(RuntimeIndicatorExample))]
    public sealed class EnemyAimExample : MonoBehaviour
    {
        [SerializeField] private Transform target;
        private RuntimeIndicatorExample aim;
        private void Awake() => aim = GetComponent<RuntimeIndicatorExample>();
        private void Update()
        {
            if (target != null) aim.AimAt(target.position);
        }
        // Call these from your enemy's attack states or an Animation Event.
        public void BeginWarning() => aim.ShowIndicator();
        public void EndWarning() => aim.HideIndicator();
    }
}
