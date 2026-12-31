namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Evolutions
{
    public interface IEvolutionState
    {
        bool Owns(string evolutionId);

        bool TryAcquire(string evolutionId);

        void Clear();
    }
}
