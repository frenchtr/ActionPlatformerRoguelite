namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    public interface IBlockTuning
    {
        float ChipDamageFraction { get; set; }

        void CaptureBaseline();

        void SetBaseline(float chipDamageFraction);

        void ResetTuning();
    }
}