using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.ClearCriteria;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Clearable foe stub. Reports death to kill-target criteria via <see cref="DiedSignal"/>.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public class RoomClearTarget : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private bool isElite;

        private KillTargetsClearCriteria criteria;
        private bool wasReported;
        private ISignalBus Bus => this.signalBus;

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

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.wasReported || this.criteria == null)
            {
                return;
            }

            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            this.IsDead = true;
            this.wasReported = true;
            this.criteria.ReportDead(this);
        }
    }
}
