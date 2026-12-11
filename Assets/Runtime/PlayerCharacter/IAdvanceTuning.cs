namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public interface IAdvanceTuning
    {
        float AdvanceSpeed { get; set; }

        float Duration { get; set; }

        float Cooldown { get; set; }

        void ResetTuning();
    }
}
