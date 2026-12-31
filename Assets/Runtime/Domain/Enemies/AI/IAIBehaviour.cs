namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    /// <summary>
    /// Common execution contract for modular AI locomotion and combat verb components.
    /// </summary>
    public interface IAIBehaviour
    {
        bool IsRunning { get; }

        bool CanRun { get; }

        bool Begin();

        void Cancel();
    }
}
