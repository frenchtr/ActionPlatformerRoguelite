namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    public interface IBlockTuning
    {
        float ChipDamageFraction { get; set; }

        void CaptureBaseline();

        void SetBaseline(float chipDamageFraction);

        void ResetTuning();
    }
}