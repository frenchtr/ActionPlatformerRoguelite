namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public enum AbilityPhase
    {
        Idle = 0,
        CheckingConditions = 1,
        Windup = 2,
        CommittingCosts = 3,
        Aiming = 4,
        Resolving = 5,
        Delivering = 6,
        ApplyingEffects = 7,
        Recovery = 8,
        Ending = 9,
        Channeling = 10,
    }
}
