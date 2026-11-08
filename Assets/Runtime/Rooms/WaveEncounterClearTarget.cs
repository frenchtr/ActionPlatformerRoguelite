using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms
{
    /// <summary>
    /// Clear participant that completes when <see cref="RoomWaveDirector"/> finishes its finite waves.
    /// Lets Horde rooms use real waves while still clearing via <see cref="KillTargetsClearCriteria"/>.
    /// </summary>
    [RequireComponent(typeof(RoomWaveDirector))]
    public class WaveEncounterClearTarget : MonoBehaviour
    {
        [SerializeField]
        private RoomWaveDirector director;

        private KillTargetsClearCriteria criteria;
        private bool wasReported;

        public void Bind(KillTargetsClearCriteria killCriteria)
        {
            this.criteria = killCriteria;
            this.criteria?.Register(this);
        }

        private void Awake()
        {
            if (this.director == null)
            {
                this.director = this.GetComponent<RoomWaveDirector>();
            }
        }

        private void Update()
        {
            if (this.wasReported || this.criteria == null || this.director == null)
            {
                return;
            }

            if (!this.director.IsCleared)
            {
                return;
            }

            this.wasReported = true;
            this.criteria.ReportDead(this);
        }
    }
}
