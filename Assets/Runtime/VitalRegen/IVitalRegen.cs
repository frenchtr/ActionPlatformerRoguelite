namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.VitalRegen
{
    public interface IVitalRegen
    {
        float HealthPerSecond { get; }

        float ManaPerSecond { get; }

        void AddHealthRegen(float amount);

        void AddManaRegen(float amount);

        void CaptureBaseline();

        void ResetTuning();
    }
}