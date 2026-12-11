namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.IncomingDamageReduction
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