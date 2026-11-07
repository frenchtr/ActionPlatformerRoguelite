using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    [RequireComponent(typeof(HealthBehaviour))]
    public class KillableBehaviour : MonoBehaviour
    {
        [Header("Death")]
        [SerializeField]
        private bool destroyOnKill;
        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private HealthBehaviour healthBehaviour;
        private Killable killable;

        public Killable Killable => this.killable;

        public bool IsKilled => this.killable is { IsKilled: true };

        private void Awake()
        {
            this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            this.killable = new Killable(
                this.healthBehaviour,
                this.signalBus,
                this.destroyOnKill,
                () => Destroy(this.gameObject));
        }

        private void OnDestroy()
        {
            this.killable?.Dispose();
        }
    }
}
