namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Combat content a host runs once <see cref="EncounterSession"/> is armed.
    /// Scripts are plain classes the host constructs.
    /// </summary>
    public interface IEncounterScript
    {
        void OnSessionArmed();

        void Tick(float deltaTime);

        void OnCombatantDied();

        void OnPlayerEnteredRoom();

        bool IsCleared { get; }

        bool SuppressClearPublish { get; }
    }
}
