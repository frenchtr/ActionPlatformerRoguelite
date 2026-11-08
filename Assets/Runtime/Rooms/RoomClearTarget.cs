using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Stub clearable foe for APR-20. Reports death to kill-target clear criteria when health hits zero.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public class RoomClearTarget : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private bool isElite;

        private KillTargetsClearCriteria criteria;
        private bool wasReported;

        public bool IsElite => this.isElite;

        public bool IsDead { get; private set; }

        public void Bind(KillTargetsClearCriteria killCriteria)
        {
            this.criteria = killCriteria;
            this.criteria?.Register(this);
        }

        private void Awake()
        {
            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }
        }

        private void Update()
        {
            if (this.wasReported || this.criteria == null || this.healthBehaviour?.Health == null)
            {
                return;
            }

            if (this.healthBehaviour.Health.Current.Value > 0f)
            {
                return;
            }

            this.IsDead = true;
            this.wasReported = true;
            this.criteria.ReportDead(this);
            this.gameObject.SetActive(false);
        }
    }
}
