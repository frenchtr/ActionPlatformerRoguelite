namespace TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter
{
    public interface IDashTuning
    {
        float DashSpeed { get; set; }

        float Duration { get; set; }

        float Cooldown { get; set; }

        float InvulnerabilityDuration { get; set; }

        float InvulnerabilityDelay { get; set; }

        void ResetTuning();
    }
}