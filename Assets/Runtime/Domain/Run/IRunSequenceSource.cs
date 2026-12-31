namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run
{
    /// <summary>
    /// Authoring source for a <see cref="RunSequence"/>.
    /// </summary>
    public interface IRunSequenceSource
    {
        int Count { get; }

        EncounterChainEntry GetEntry(int index);
    }
}
