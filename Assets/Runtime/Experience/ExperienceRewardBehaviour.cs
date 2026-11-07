using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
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
            this.Bus?.Subscribe<KilledSignal>(this.OnKilled);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<KilledSignal>(this.OnKilled);
        }

        private void OnKilled(KilledSignal signal)
        {
            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            if (signal.Killer is not Component killerComponent)
            {
                return;
            }

            var hasExperience = killerComponent.GetComponentInParent<IHasExperience>();
            if (hasExperience?.Experience == null)
            {
                return;
            }

            hasExperience.Experience.Gain(this, this.amount);
        }
    }
}
