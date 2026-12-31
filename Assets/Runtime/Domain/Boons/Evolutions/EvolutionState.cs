using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions
{
    public sealed class EvolutionState : IEvolutionState
    {
        private readonly HashSet<string> acquired = new();

        public IReadOnlyCollection<string> AcquiredIds => this.acquired;

        public bool Owns(string evolutionId)
        {
            return !string.IsNullOrEmpty(evolutionId) && this.acquired.Contains(evolutionId);
        }

        public bool TryAcquire(string evolutionId)
        {
            if (string.IsNullOrEmpty(evolutionId) || this.acquired.Contains(evolutionId))
            {
                return false;
            }

            this.acquired.Add(evolutionId);
            return true;
        }

        public void Clear()
        {
            this.acquired.Clear();
        }
    }
}
