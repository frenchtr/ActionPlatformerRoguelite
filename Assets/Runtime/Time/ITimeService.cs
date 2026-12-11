namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Facade for the gameplay <see cref="TimeClock"/>. The clock and its scopes own scale.
    /// </summary>
    public interface ITimeService
    {
        TimeClock Gameplay { get; }

        void Initialize();

        void Dispose();
    }
}
