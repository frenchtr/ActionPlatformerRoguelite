using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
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
            this.experience.Reset();
        }

        private void OnDestroy()
        {
            this.experience?.Dispose();
        }
    }
}
