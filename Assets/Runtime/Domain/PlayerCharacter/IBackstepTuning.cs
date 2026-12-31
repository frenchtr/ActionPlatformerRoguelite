namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    public interface IBackstepTuning
    {
        float Cooldown { get; set; }

        void ResetTuning();
    }
}
