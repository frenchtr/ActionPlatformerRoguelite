using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Evolutions
{
    public class EvolutionStateBehaviour : MonoBehaviour, IEvolutionState
    {
        private readonly EvolutionState state = new();

        public bool Owns(string evolutionId)
        {
            return this.state.Owns(evolutionId);
        }

        public bool TryAcquire(string evolutionId)
        {
            return this.state.TryAcquire(evolutionId);
        }

        public void Clear()
        {
            this.state.Clear();
        }
    }
}
