using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions
{
    public class EvolutionStateBehaviour : MonoBehaviour, IEvolutionState
    {
        private readonly EvolutionState state = new();

        public System.Collections.Generic.IReadOnlyCollection<string> AcquiredIds => this.state.AcquiredIds;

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
