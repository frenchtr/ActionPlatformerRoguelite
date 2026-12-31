namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    public interface IBackstepTuning
    {
        float Cooldown { get; set; }

        void ResetTuning();
    }
}
