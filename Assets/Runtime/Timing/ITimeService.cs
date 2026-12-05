namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Owns <see cref="UnityEngine.Time.timeScale"/> through stacked named scopes.
    /// Highest-priority active scope wins. Empty stack restores scale 1.
    /// </summary>
    public interface ITimeService
    {
        float EffectiveScale { get; }

        bool IsPaused { get; }

        TimeScopeHandle BeginScope(string id, float scale, int priority);

        void ClearScope(string id);
    }
}
