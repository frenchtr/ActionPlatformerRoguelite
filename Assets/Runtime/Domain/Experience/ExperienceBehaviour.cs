using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.RunEconomy;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Experience
{
    public class ExperienceBehaviour : MonoBehaviour, IHasExperience
    {
        [Header("Base Values")]
        [SerializeField]
        private float baseRequired = 100f;
        [SerializeField]
        private int startingLevel = 1;
        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private Experience experience;

        public Experience Experience => this.experience;

        IExperience IHasExperience.Experience => this.experience;

        private void Awake()
        {
            this.experience = new Experience(this, this.signalBus, this.baseRequired, this.startingLevel);
            this.WireXpMultiplier();
            this.experience.Reset();
        }

        private void WireXpMultiplier()
        {
            IRunRewardScalars scalars = null;
            var host = this.GetComponent<RunHostBehaviour>()
                ?? this.GetComponentInParent<RunHostBehaviour>();
            if (host != null)
            {
                host.TryGet(out scalars);
            }

            scalars ??= this.GetComponent<IRunRewardScalars>()
                ?? this.GetComponentInParent<IRunRewardScalars>();

            this.experience.GetXpMultiplier = () => scalars?.XpGain?.Value ?? 1f;
        }

        private void OnDestroy()
        {
            this.experience?.Dispose();
        }
    }
}
