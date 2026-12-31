using TravisRFrench.ActionPlatformerRoguelite.Domain.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Health
{
    /// <summary>
    /// Vitals owner. Health, Mana, and Sustain.
    /// </summary>
    public interface IVitals
    {
        IHealth Health { get; }

        IMana Mana { get; }

        void ResetForNewRun();
    }
}
