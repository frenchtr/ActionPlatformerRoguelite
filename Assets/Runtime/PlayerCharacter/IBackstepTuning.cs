namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IBackstepTuning
    {
        float Cooldown { get; set; }

        void ResetTuning();
    }
}
