namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.IncomingDamageReduction
{
    public interface IIncomingDamageReduction
    {
        float ReductionFraction { get; }

        float MaxReduction { get; }

        void AddReduction(float amount);

        void CaptureBaseline();

        void ResetTuning();
    }
}