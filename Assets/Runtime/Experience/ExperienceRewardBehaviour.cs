using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    /// <summary>
    /// Grants XP to the killer when this entity dies (<see cref="DiedSignal"/>).
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public class ExperienceRewardBehaviour : MonoBehaviour, IExperienceReward
    {
        [SerializeField]
        private float amount = 25f;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private HealthBehaviour healthBehaviour;

        public float Amount => this.amount;

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            this.healthBehaviour = this.GetComponent<HealthBehaviour>();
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
            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            if (signal.Source is not Component killerComponent)
            {
                return;
            }

            var behaviour = killerComponent.GetComponentInParent<ExperienceBehaviour>();
            if (behaviour != null && behaviour.Experience != null)
            {
                behaviour.Experience.Gain(this, this.amount, this.transform.position);
                return;
            }

            var hasExperience = killerComponent.GetComponentInParent<IHasExperience>();
            hasExperience?.Experience?.Gain(this, this.amount);
        }
    }
}
