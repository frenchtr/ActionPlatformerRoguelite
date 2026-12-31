using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals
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
