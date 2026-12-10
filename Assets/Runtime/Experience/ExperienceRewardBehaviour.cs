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

            var hasExperience = killerComponent.GetComponentInParent<IHasExperience>();
            if (hasExperience?.Experience == null)
            {
                return;
            }

            if (hasExperience is ExperienceBehaviour behaviour && behaviour.Experience != null)
            {
                behaviour.Experience.Gain(this, this.amount, this.transform.position);
                return;
            }

            hasExperience.Experience.Gain(this, this.amount);
        }
    }
}
