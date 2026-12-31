namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions
{
    public interface IEvolutionState
    {
        bool Owns(string evolutionId);

        bool TryAcquire(string evolutionId);

        void Clear();
    }
}
